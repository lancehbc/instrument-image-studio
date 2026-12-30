import cv2, numpy as np, math
from PIL import Image

def component(a,threshold):
    n,labels,stats,_=cv2.connectedComponentsWithStats((a>=threshold).astype(np.uint8),8)
    if n<2:raise ValueError('没有主体')
    return labels==(1+np.argmax(stats[1:,4]))

def trim(p):
    a=p[:,:,3]
    main=component(a,90)
    # Allow only the soft fringe of the principal opaque body.
    support=cv2.dilate(main.astype('uint8'),np.ones((9,9),np.uint8))
    a[(support==0)|(a<5)]=0
    a[~component(a,1)]=0
    p[a==0]=0
    x,y,w,h=cv2.boundingRect(a)
    return p[y:y+h,x:x+w].copy()

def axis(p):
    h,w=p.shape[:2]
    a=p[int(h*.56):int(h*.965),:,3].astype('float64')
    y=np.arange(len(a),dtype=float)
    width=a.sum(axis=1)/255
    x=(a@np.arange(w))/np.maximum(1,width*255)
    med=np.median(width)
    keep=(width>3)&(abs(width-med)<max(3,med*.19))
    for _ in range(4):
        if keep.sum()<20 or np.ptp(y[keep])<h*.12:return 0,False
        k,d=np.polyfit(y[keep],x[keep],1)
        delta=abs(x-(k*y+d))
        keep &= delta<max(1.6,3*np.median(delta[keep]))
    angle=math.degrees(math.atan(k))
    valid=abs(angle)<15 and med<.28*h and keep.sum()>.13*h and np.std(delta[keep])<max(1.5,med*.05)
    # Balance the long shaft against the lower straight section when the mask
    # follows a reflection more closely on one side than the other.
    lower=keep & (y>h*.105) & (y<h*.39)
    if valid and lower.sum()>h*.18:
        slope=np.polyfit(y[lower],x[lower],1)[0]
        second=math.degrees(math.atan(slope))
        if abs(second-angle)<.75:
            angle=(angle+second)*.5
    return angle,valid

def finish(im,pad=2):
    p=trim(np.array(im.convert('RGBA')))
    angle,ok=axis(p)
    if not ok or abs(angle)<.015:angle=0
    if angle:
        h,w=p.shape[:2]
        M=cv2.getRotationMatrix2D(((w-1)/2,(h-1)/2),-angle,1)
        W,H=np.ceil(abs(M[:,:2])@np.array([w,h])).astype(int)+10
        M[:,2]+=[(W-w)/2,(H-h)/2]
        f=p.astype('float32')
        f[:,:,:3]*=f[:,:,3:4]/255
        f=cv2.warpAffine(f,M,(int(W),int(H)),flags=cv2.INTER_CUBIC)
        f[:,:,:3]*=255/np.maximum(f[:,:,3:4],1)
        p=trim(np.clip(f+.5,0,255).astype('uint8'))
    residual,valid=axis(p)
    return Image.fromarray(np.pad(p,((pad,pad),(pad,pad),(0,0)))),angle,residual,ok and valid and abs(residual)<.3

