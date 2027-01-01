import atexit, http.client, json, os, socket, subprocess, sys, time, tempfile, hmac, hashlib, base64, struct, glob
ROOT=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
KIDS=[]
class S:
    """One running server, Python or C#."""
    def __init__(s, kind, port, dir=None, **set):
        s.kind,s.port=kind,port; s.dir=dir or tempfile.mkdtemp(prefix="arr"); s.n=0
        f=s.dir+"/settings.json"; o=json.load(open(f)) if os.path.exists(f) else {}
        o.update(dict(port=port,trustProxy=True,adminPort=port+1000,panelPort=port+2000),**set); json.dump(o,open(f,"w")); s.start()
    def start(s,*more):
        cmd=[os.environ.get("PY",sys.executable),ROOT+"/server.py","--data",s.dir,"--no-panel",*more] if s.kind=="py" else ["dotnet",os.path.expanduser("~/cs/out/ArrowythmServer.dll"),s.dir]
        s.out=open(s.dir+"/out.txt","a"); s.p=subprocess.Popen(cmd,stdin=subprocess.PIPE,stdout=s.out,stderr=s.out,text=True); atexit.register(s.p.kill); KIDS.append(s.p)
        for _ in range(100):
            time.sleep(.1)
            try: socket.create_connection(("127.0.0.1",s.port),1).close(); break
            except OSError: pass
        else: raise SystemExit(open(s.dir+"/out.txt").read())
    def stop(s): s.p.terminate(); s.p.wait(10)
    def fresh(s): s.n+=1; return "10.%d.%d.%d"%(s.port%200,s.n//250,s.n%250)
    def ask(s,m,p,b=None,t=None,f=None,raw=False,v=None):
        c=http.client.HTTPConnection("127.0.0.1",s.port,timeout=15); h={"X-Forwarded-For":f or s.fresh(),"Connection":"close"}
        if v is not None: h["X-Arrowythm-Version"]=v
        if t: h["Authorization"]="Bearer "+t
        if b is not None: h["Content-Type"]="application/json"; b=json.dumps(b)
        c.request(m,p,b,h); r=c.getresponse(); x=r.read(); c.close(); return r.status,(x if raw else json.loads(x))
    def reg(s,n,code=None,pw="good pass 9x"):
        b=dict(name=n,password=pw,terms=True)
        if code: b["ownerCode"]=code
        return s.ask("POST","/v1/register",b)
    def code(s): return open(s.dir+"/owner-setup-code.txt").read().strip()
    def raw(s,data,wait=2):
        c=socket.create_connection(("127.0.0.1",s.port)); c.settimeout(wait); c.sendall(data)
        try: return c.recv(4096).decode("latin1")
        except OSError: return "timeout"
        finally: c.close()
    def hub(s,do,key=None,**kw):
        c=http.client.HTTPConnection("127.0.0.1",s.port+1000,timeout=20)
        c.request("POST","/hub",json.dumps(dict(kw,do=do)),{"Content-Type":"application/json","Authorization":"Bearer "+(key or open(s.dir+"/panel-key.txt").read()),"Connection":"close"})
        r=c.getresponse(); return r.status,json.loads(r.read())
def totp(sec,d=0):
    x=hmac.new(base64.b32decode(sec),struct.pack(">q",int(time.time())//30+d),hashlib.sha1).digest(); at=x[19]&15
    return "%06d"%((struct.unpack(">I",x[at:at+4])[0]&0x7fffffff)%1000000)
KEPT=[0,1,3,4,12,14,19,21]      # arrows that are still in the game, and mean the same to the old C# server
def lv(n=20,song=0,step=12,kinds=30,**kw):
    o=dict(v=1,tune="" if song else "battle",song=song,name="SONG X" if song else "",by="ARTIST" if song else "",bpm=120,offset=0,speed=10,hits=5,notes=[x for i in range(n) for x in (step if i else 0,KEPT[i%min(kinds,len(KEPT))],i%8)])
    o.update(kw); return json.dumps(o)
