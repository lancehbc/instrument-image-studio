from pathlib import Path
import os,sys,time,csv,gc,hashlib
import numpy as np
import cv2
from PIL import Image
import onnxruntime as ort
ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/'src'))
from finish import finish
from pictures import images,load_image
MODELS={'birefnet-general':'7a35a0141cbbc80de11d9c9a28f52697',
        'birefnet-hrsod':'c017ade5de8a50ff0fd74d790d268dda',
        'isnet-general-use':'fc16ebd8b0c10d971d3513d564d01e29'}
ort.set_default_logger_severity(3)
def load(name,gpu=True):
    path=ROOT/'models'/(name+'.onnx')
    with path.open('rb') as f:
        if hashlib.file_digest(f,'md5').hexdigest()!=MODELS[name]:raise ValueError('模型校验失败')
    opt=ort.SessionOptions()
    opt.intra_op_num_threads=4
    opt.enable_mem_pattern=False
    opt.enable_cpu_mem_arena=False
    providers=['CPUExecutionProvider']
    if gpu and 'DmlExecutionProvider' in ort.get_available_providers():providers.insert(0,'DmlExecutionProvider')
    return ort.InferenceSession(str(path),opt,providers=providers)
def infer(sess,name,img):
    a=np.asarray(img.resize((1024,1024),Image.Resampling.LANCZOS),np.float32)
    a/=max(1,a.max())
    bi=name.startswith('birefnet')
    if bi:
        a-=(.485,.456,.406)
        a/=(.229,.224,.225)
    else:a-=.5
    pred=sess.run(None,{sess.get_inputs()[0].name:np.ascontiguousarray(a.transpose(2,0,1)[None])})[0].squeeze()
    if bi:pred=1/(1+np.exp(-np.clip(pred,-35,35)))
    if not np.isfinite(pred).all() or np.ptp(pred)<.08:raise ValueError('蒙版异常')
    return np.rint(255*(pred-pred.min())/np.ptp(pred)).astype('uint8')
def assess(img,mask):
    # All checks run on the same 1024 square as the network, before any scaling back.
    h,w=mask.shape
    binary=(mask>=128).astype('uint8')
    n,labels,stats,_=cv2.connectedComponentsWithStats(binary,8)
    if n<2:return 0,['空蒙版'],mask
    idx=1+np.argmax(stats[1:,4])
    x,y,bw,bh,area=stats[idx].tolist()
    main=labels==idx
    issues=[]
    def check(bad,reason):
        if bad:issues.append(reason)
    check(bh<.55*h or y>.36*h,'主体过短或位置异常')
    check(area>.32*h*w or area<.012*h*w or bw>.68*w,'主体面积异常')
    check(binary.sum()-area>max(100,.005*area),'分离前景')
    check(x<3 or x+bw>w-3 or y<3 or y+bh>h-3,'主体触边')
    # Restrict green evidence to the studio centre, excluding peripheral props.
    rgb=np.asarray(img.resize((w,h)),dtype=np.int16)
    r,g,b=rgb.transpose(2,0,1)
    green=(g<155)&(g>r+5)&(g>=b-6)
    green[:,:w//4]=False;green[:,3*w//4:]=False;green[h*2//3:]=False
    coverage=(main&green).sum()/max(1,green.sum())
    check(green.sum()<500 or coverage<.94,'表头覆盖不足')
    end=y+bh
    start=y+int(bh*.68)
    shaft=main[start:end-4]
    widths=shaft.sum(axis=1)
    if len(widths)<30:return 0,issues+['缺探杆'],mask
    wid=np.median(widths)
    variation=np.mean(np.abs(widths-wid)>max(wid*.32,4))
    check(wid<6 or wid>bw*.54 or variation>.18,'探杆宽度异常')
    opacity=np.mean(mask[start:end-4][shaft])/255
    check(opacity<.94,'探杆半透明')
    # A continuation with two contrasting sides below the detected tip suggests a cut.
    yy=np.arange(len(widths))
    centers=np.where(shaft)[1]
    cx=np.bincount(np.where(shaft)[0],weights=centers,minlength=len(widths))/np.maximum(1,widths)
    slope,offset=np.polyfit(yy,cx,1)
    check(abs(slope)>.42 or np.std(cx-slope*yy)>max(4,wid*.12),'探杆偏移')
    gray=cv2.cvtColor(rgb.astype(np.uint8),cv2.COLOR_RGB2GRAY).astype(float)
    def contrast(rows):
        middle=np.rint(offset+slope*(rows-start)).astype(int)
        def sample(scale):return gray[rows,np.clip(middle+int(scale*wid),0,w-1)]
        return np.minimum(sample(-.83),sample(.83))-(sample(0)+sample(.21)+sample(-.21))/3
    after=np.arange(end+3,min(h,end+29))
    before=contrast(np.arange(start,end-6))
    if len(after)>9:
        check(np.mean(contrast(after)>max(6,np.median(before)*.38))>.55,'尖端可能截断')
    # Keep the connected soft outline. Isolated background artifacts are not product parts.
    support=cv2.dilate(main.astype('uint8'),np.ones((7,7),np.uint8))
    clean=mask*support
    clean[clean<3]=0
    score=100-15*len(issues)-10*(1-coverage)-5*variation-8*(1-opacity)
    return round(float(score),2),issues,clean

def batch(files,out):
    out.mkdir(parents=True,exist_ok=False)
    best={}
    used=set()
    outputs={}
    errors={}
    for f in files:
        name=f.stem+'.png'
        i=1
        while name.casefold() in used:
            i+=1
            name=f.stem+' ('+str(i)+').png'
        used.add(name.casefold())
        outputs[f]=name
    pending=list(files)
    with (out/'逐次检测.csv').open('w',encoding='utf-8-sig',newline='') as log:
        writer=csv.writer(log)
        writer.writerow(['文件','模型','设备','评分','检测'])
        for name in ['isnet-general-use','birefnet-general','birefnet-hrsod']:
            if not pending:break
            gpu=name.startswith('isnet')
            session=None
            print(f'加载 {name}，本轮 {len(pending)} 张',flush=True)
            next_round=[]
            for i,f in enumerate(pending):
                try:
                    try:
                        original=load_image(f)
                    except Exception as err:
                        errors[f]='无法读取图片 '+str(err)[:160]
                        writer.writerow([f.name,name,'','',errors[f]])
                        continue
                    with original:
                        img=original.convert('RGB')
                    try:
                        if session is None:session=load(name,gpu)
                        mask=infer(session,name,img)
                    except Exception:
                        if not gpu:raise
                        gpu=False
                        session=None;gc.collect()
                        session=load(name,False)
                        mask=infer(session,name,img)
                    score,issues,clean=assess(img,mask)
                    writer.writerow([f.name,name,session.get_providers()[0],score,'、'.join(issues) or '通过'])
                    if clean.max()>0 and (f not in best or score>best[f][0]):
                        best[f]=(score,name,issues,cv2.imencode('.png',clean)[1])
                    if issues:next_round.append(f)
                    print(f'{name} {i+1}/{len(pending)} {f.name} '+('、'.join(issues) or '通过'),flush=True)
                except Exception as error:
                    writer.writerow([f.name,name,'','',str(error)[:240]])
                    next_round.append(f)
                    if session is None:
                        next_round.extend(pending[i+1:])
                        break
                log.flush()
            session=None;gc.collect()
            pending=next_round
    ok=review=failed=0
    with (out/'结果.csv').open('w',encoding='utf-8-sig',newline='') as log:
        writer=csv.writer(log);writer.writerow(['原图','选用模型','评分','状态','问题','旋转角','复测角','输出文件'])
        for f in files:
            if f not in best:
                writer.writerow([f.name,'','','失败',errors.get(f,'无有效蒙版，详见逐次检测.csv'),'','','']);failed+=1;continue
            score,name,issues,blob=best[f]

            try:
                alpha=Image.fromarray(cv2.imdecode(blob,cv2.IMREAD_GRAYSCALE))
                with load_image(f) as source:
                    im=source.convert('RGBA')
                    a=alpha.resize(im.size,Image.Resampling.BICUBIC)
                    if 'A' in source.getbands():
                        a=Image.fromarray(np.minimum(np.asarray(a),np.asarray(source.getchannel('A'))))
                    im.putalpha(a)
                    try:
                        im,angle,residual,aligned=finish(im)
                    except ValueError as err:
                        writer.writerow([f.name,name,score,'失败',str(err),'','',''])
                        failed+=1
                        continue
                    if not aligned:issues=issues+['轴线需复核']
                    label='待确认' if issues else '透明PNG'
                    folder=out/label
                    folder.mkdir(exist_ok=True)
                    target=folder/outputs[f]
                    with target.open('xb') as dest:
                        im.save(dest,format='PNG',icc_profile=source.info.get('icc_profile'),dpi=source.info.get('dpi',(96,96)),compress_level=2)
            except (ValueError,OSError,TypeError) as err:
                writer.writerow([f.name,name,score,'失败',str(err),'','',''])
                failed+=1
                continue
            writer.writerow([f.name,name,score,label,'、'.join(issues),round(angle,4),round(residual,4),outputs[f]])
            if issues:review+=1
            else:ok+=1
    print(f'自动通过 {ok} 张，待确认 {review} 张，失败 {failed} 张',flush=True)
    if errors:print(f'自动通过 {ok} 张，待确认 {review} 张，失败 {failed} 张。'+next(iter(errors.values()))[:110],flush=True)
    return failed
if __name__=='__main__':
    folder=Path(sys.argv[1])
    files=images(folder) if folder.is_dir() else [Path(x) for x in folder.read_text('utf-8-sig').splitlines()]
    if not files:sys.exit('目录中没有支持的图片')
    out=ROOT/'本地抠图'/(time.strftime('%Y%m%d_%H%M%S')+'_'+str(time.time_ns()%1000000000))
    print(out,flush=True)
    sys.exit(1 if batch(files,out) else 0)
