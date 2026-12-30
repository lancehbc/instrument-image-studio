import os,sys,json,secrets,queue,threading,subprocess,re,math,socket
from pathlib import Path
from http.server import BaseHTTPRequestHandler,ThreadingHTTPServer

ROOT=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(ROOT/'src'))
from pictures import images
IN=ROOT/'AI输入'
OUT=ROOT/'AI输出'
jobs={}
todo=queue.Queue(6)
key=secrets.token_hex(32)
def plain(p):
    return not p.is_symlink() and not p.is_junction()
def inputs(name):
    if not isinstance(name,str) or re.fullmatch(r'[\w-]{1,64}',name) is None:raise ValueError()
    d=IN/name
    if not all(plain(p) for p in [IN,OUT,d]) or not d.is_dir():raise ValueError()
    files=images(d)
    if not 1<=len(files)<=500 or any(not plain(p) or not p.is_file() for p in files):raise ValueError()
    return files
def options(data):
    if not isinstance(data,dict) or data.get('action') not in ['trim','orient','cutout','background']:raise ValueError()
    inputs(data.get('folder'))
    params=[]
    for k,d,lo,hi in [('width',1000,1,10000),('height',667,1,10000),('x',50,0,100),('y',58,0,100),('box_width',88,1,100),('box_height',72,1,100),('padding',2,0,200)]:
        v=data.get(k,d)
        if type(v) not in (float,int) or not lo<=v<=hi or (k in ('width','height','padding') and type(v)!=int):raise ValueError()
        params.append(v)
    if params[0]*params[1]>32000000 or data.get('format','png') not in ['jpg','png']:raise ValueError()
    return [data['action'],data['folder'],*map(str,params[:6]),data.get('format','png'),str(params[-1])]
def worker():
    while True:
        id,args=todo.get()
        job=jobs[id];job.update(status='running')
        try:
            files=inputs(args[1]);dest=OUT/id
            if args[0]=='cutout':
                cmd=[sys.executable,'-B','-I','-X','utf8',str(Path(__file__)),'cutout',id,args[1]]
            else:cmd=[str(ROOT/'图片裁切摆正.exe'),'--worker',args[0],id,*args[1:]]
            code=subprocess.run(cmd,cwd=ROOT,stdin=subprocess.DEVNULL,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,creationflags=subprocess.CREATE_NO_WINDOW).returncode
            results=[p for p in dest.rglob('*') if p.suffix.lower() in ('.png','.jpg')]
            review=sum('待确认' in p.parts for p in results)
            status='failed' if not results else 'partial' if code or len(results)!=len(files) else 'done'
            job.update(status=status,count=len(results),review=review,output=str(dest))
        except Exception:job.update(status='failed')
        finally:todo.task_done()
class Handler(BaseHTTPRequestHandler):
    def log_message(self,*a):pass
    def setup(self):
        super().setup();self.connection.settimeout(6)
    def reply(self,status,obj):
        body=json.dumps(obj,ensure_ascii=False).encode()
        self.send_response(status);self.send_header('Content-Type','application/json; charset=utf-8')
        self.send_header('Cache-Control','no-store');self.send_header('Content-Length',str(len(body)));self.end_headers()
        self.wfile.write(body)
    def handle_api(self):
        if self.headers.get('Origin') or self.headers.get('Host')!='127.0.0.1:'+str(self.server.server_port) or not secrets.compare_digest(self.headers.get('Authorization','').encode(),('Bearer '+key).encode()):
            return self.reply(403,{'error':'forbidden'})
        if self.command=='GET':
            if self.path=='/v1/health':return self.reply(200,{'version':'2.1','actions':['orient','cutout','trim','background']})
            if self.path.startswith('/v1/jobs/') and self.path[9:] in jobs:return self.reply(200,jobs[self.path[9:]].copy())
        elif self.path=='/v1/jobs':
            try:
                n=int(self.headers.get('Content-Length','0'))
                if not 0<n<=4096 or self.headers.get_content_type()!='application/json':raise ValueError()
                args=options(json.loads(self.rfile.read(n)))
            except Exception:return self.reply(400,{'error':'invalid options or input folder'})
            if todo.full():return self.reply(429,{'error':'queue full'})
            id=secrets.token_hex(16);jobs[id]={'id':id,'status':'queued'}
            try:todo.put_nowait((id,args))
            except queue.Full:
                jobs.pop(id,None);return self.reply(429,{'error':'queue full'})
            return self.reply(202,{'id':id})
        self.reply(404,{'error':'not found'})
    do_GET=do_POST=handle_api
class Server(ThreadingHTTPServer):
    allow_reuse_address=False
    def server_bind(self):
        self.socket.setsockopt(socket.SOL_SOCKET,socket.SO_EXCLUSIVEADDRUSE,1)
        self.socket.bind(self.server_address)
        self.server_port=self.socket.getsockname()[1]
if __name__=='__main__':
    if sys.argv[1]=='cutout':
        sys.path.insert(0,str(ROOT/'src'))
        import segment
        assert re.fullmatch('[0-9a-f]{32}',sys.argv[2])
        sys.exit(int(bool(segment.batch(inputs(sys.argv[3]),OUT/sys.argv[2]))))
    IN.mkdir(exist_ok=True);OUT.mkdir(exist_ok=True)
    with Server(('127.0.0.1',int(sys.argv[1])),Handler) as server:
        threading.Thread(target=worker,daemon=True).start()
        threading.Thread(target=server.serve_forever,daemon=True).start()
        print(key,flush=True)
        sys.stdin.readline()
        server.shutdown()
        todo.join()
