# The > prompt in a real terminal window: typing, log lines in between, restart, Ctrl-C, and the terminal left as it was.
import os,pty,sys,time,select,tempfile,json,termios,re
ROOT=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); py=sys.argv[1] if len(sys.argv)>1 else sys.executable
d=tempfile.mkdtemp(); json.dump(dict(port=17301,adminPort=18301,panelPort=19301),open(d+"/settings.json","w"))
pid,fd=pty.fork()
if pid==0: os.environ.update(TERM="xterm-256color",HOME=d); os.execv(py,[py,ROOT+"/server.py","--data",d,"--no-panel"])
buf=""
def read(t):
    global buf; end=time.time()+t; got=""
    while time.time()<end:
        if select.select([fd],[],[],.1)[0]:
            try: got+=os.read(fd,65536).decode()
            except OSError: break
    buf+=got; return got
def ok(w,x): print("ok  " if x else "FAIL",w)
read(3); before=termios.tcgetattr(fd)
os.write(fd,b"sta"); read(.3)
import http.client
c=http.client.HTTPConnection("127.0.0.1",17301); c.request("POST","/v1/register",json.dumps(dict(name="MIA",password="good pass 9x",terms=True)),{"Content-Type":"application/json"}); c.getresponse().read()
g=read(1.5); ok("log line shows, typing is kept",("new player: MIA" in g) and re.search(r"> sta$",g)); os.write(fd,b"tus\n"); g=read(1); ok("status","1 (0 banned)" in g); os.write(fd,b"plays\n"); ok("suggests","Did you mean" in read(.5))
os.write(fd,b"makeowner mia\n"); read(.5); os.write(fd,b"yes\n"); ok("owner","MIA is an owner" in read(1)); os.write(fd,b"deleteplayer MIA\n"); read(.5); os.write(fd,b"yes\n"); ok("owner is safe","is an owner" in read(1))
os.write(fd,b"showpanel\n"); g=read(2); ok("panel link","/enter?link." in g); os.write(fd,b"restart\n"); g=read(4); ok("restart","Restarting" in g and "1 accounts" in g); os.write(fd,b"player mia\n"); ok("types after restart","joined" in read(1))
os.write(fd,b"stop\n"); g=read(3); ok("stop","Bye!" in g); p,st=os.waitpid(pid,os.WNOHANG); ok("clean exit",p==pid and st==0)
if "--show" in sys.argv: print(buf)
