# Attacks and hub checks. Run all parts at once: python3 attack.py
import random, re, threading, shutil, stat, ssl, zipfile, signal
from concurrent.futures import ThreadPoolExecutor
from client import *
sys.path.insert(0,ROOT); import panel as PM
good=0; bad=[]
def ok(what,x):
    global good
    if x: good+=1
    else: bad.append(what); print("FAIL",what,flush=True)
def boot2fa(s):
    own=s.reg("BOSS",s.code())[1]["token"]; sec=s.ask("POST","/v1/2fa/start",dict(password="good pass 9x"),own)[1]["secret"]; s.ask("POST","/v1/2fa/confirm",dict(code=totp(sec,-1)),own); return own
def broken():
    s=S("py",17111); J="Content-Type: application/json\r\n"; X="X-Forwarded-For: %s\r\n"
    for n,r in dict(garbage="\x16\x03\x01garbage\r\n\r\n",verb="PUT / HTTP/1.1\r\n\r\n",two="POST /v1/login HTTP/1.1\r\n"+J+"Content-Length: 2\r\nContent-Length: 40\r\n\r\n{}",chunked="POST /v1/login HTTP/1.1\r\n"+J+"Transfer-Encoding: chunked\r\n\r\n0\r\n\r\n",
        minus="POST /v1/login HTTP/1.1\r\n"+J+"Content-Length: -5\r\n\r\n",plus="POST /v1/login HTTP/1.1\r\n"+J+"Content-Length: +2\r\n\r\n{}",huge="POST /v1/login HTTP/1.1\r\n"+J+"Content-Length: 999999999\r\n\r\n",big="POST /v1/login HTTP/1.1\r\n"+J+"Content-Length: 70000\r\n\r\n",head="GET / HTTP/1.1\r\nX: "+"a"*9000+"\r\n\r\n",
        bare="GET / HTTP/1.1\nX: 1\r\n\r\n",fold="GET / HTTP/1.1\r\nA: 1\r\n b\r\n\r\n",deep="POST /v1/login HTTP/1.1\r\n"+J+"Content-Length: 4000\r\n\r\n"+"["*4000,lst="POST /v1/login HTTP/1.1\r\n"+J+"Content-Length: 2\r\n\r\n[]",utf="POST /v1/login HTTP/1.1\r\n"+J+"Content-Length: 5\r\n\r\n{\"\xff\"}",form="POST /v1/login HTTP/1.1\r\nContent-Type: text/plain\r\nContent-Length: 2\r\n\r\n{}",
        dup="POST /v1/login HTTP/1.1\r\n"+J+"Content-Length: 21\r\n\r\n{\"name\":1,\"name\":\"A\"}",sur="POST /v1/login HTTP/1.1\r\n"+J+"Content-Length: 17\r\n\r\n{\"name\":\"\\ud800\"}",pct="GET /v1/users/%zz%00 HTTP/1.1\r\n\r\n",dots="GET /../accounts/x HTTP/1.1\r\n\r\n",hub="POST /hub HTTP/1.1\r\n\r\n").items():
        a=s.raw(r.encode("latin1")); ok("broken "+n+": "+a[:20],a.startswith("HTTP/1.1 4"))
    own=boot2fa(s); mia=s.reg("MIA")[1]["token"]; id=s.ask("POST","/v1/levels",dict(name="LEVEL",data=lv()),mia)[1]["id"]
    rnd=random.Random(5); P=["register","ping","owner/player","owner/settings","2fa/confirm","me","levels","duel/find","duel/host","duel/join","duel/state","nothing"]+["levels/"+id+"/"+w for w in ("like","face","score","start","comment","uncomment","likecomment","feature","rate","x")]
    for i in range(300):
        b={k:rnd.choice([None,-1e300,1e18,"Z"*rnd.randrange(3000),True,"MIA",{},[1],0,1]) for k in "name password code do mb hours next level guest status look terms v face percent text comment on about data id at hp score combo dead ready".split()}
        p=rnd.choice(P); st,_=s.ask("POST","/v1/"+p,b,rnd.choice([own,mia])); ok("fuzz "+p,st!=500)
    for i in range(400):
        do=rnd.choice(["overview","players","player","levels","level","comments","live","security","log","settings","backups","set","act_player","rename","act_level","undelete","end_duel","block","unblock","delete_backup","restore","__init__","player_act"])
        b={k:rnd.choice([None,-1e300,1e18,"Z"*200,True,"MIA",{},[1],0,id,"../../x","delete" if i%9==0 else "like"]) for k in "q filter sort page name act hours why mb to id face comment player address values".split()}
        st,_=s.hub(do,**b); ok("hub fuzz "+do+" "+str(st),st!=500)
    ok("hub key",s.hub("overview",key="x"*43)[0]==403 and s.hub("overview",key="\u00e9".encode().decode("latin1"))[0]==403)
    log=open(s.dir+"/out.txt").read(); ok("no errors in log",'"ERROR' not in log and "Traceback" not in log); s.stop()
def floods():
    s=S("py",17112,trustProxy=False)
    n=0
    for i in range(90):
        try: n+=s.ask("GET","/v1/info",f="9.9.9.%d"%i)[0]==200
        except (OSError,http.client.HTTPException): pass
    ok("forged address ignored %d"%n,n<80); time.sleep(6)
    slow=[]
    for i in range(40):
        c=socket.create_connection(("127.0.0.1",s.port)); c.setblocking(False); slow.append(c)
        try: c.send(b"GET / HT")
        except OSError: pass
    def alive():
        k=0
        for c in slow:
            try: k+=c.recv(9)!=b""
            except BlockingIOError: k+=1
            except OSError: pass
        return k
    time.sleep(.4); k=alive(); ok("one address holds %d"%k,0<k<=16)
    for i in range(7):
        time.sleep(1)
        for c in slow:
            try: c.send(b"A")
            except OSError: pass
    k=alive(); ok("slow drip cut %d"%k,k==0); time.sleep(2); ok("serves again",s.ask("GET","/v1/info")[0]==200)
    def hit(i):
        try: return " 200 " in s.raw(b"GET /v1/info HTTP/1.1\r\nConnection: close\r\n\r\n")
        except OSError: return False
    t=time.time()
    with ThreadPoolExecutor(32) as ex: k=sum(ex.map(hit,range(3000)))
    ok("flood %d"%k,k<250); mem=[l for l in open("/proc/%d/status"%s.p.pid) if "VmRSS" in l][0].split()[1]; print("flood: %d of 3000 answered in %.1fs, memory %d MB"%(k,time.time()-t,int(mem)//1024)); x=s.hub("security")[1]; ok("noticed",x["refused"]>2000 and any(e["kind"]=="too many connections" for e in x["events"])); ok("tunnel hint",any("tunnel" in x for x in s.hub("overview")[1]["todo"])); s.stop()
def people():
    s=S("py",17113); own=boot2fa(s)
    with ThreadPoolExecutor(15) as ex: r=list(ex.map(lambda i:s.reg("RACER")[0],range(6)))
    ok("one name, one winner",r.count(200)==1)
    T={n:s.reg(n)[1]["token"] for n in ("MIA","BOB","CAT")}; H=s.hub; ip="77.1.2.3"
    def tm(n): t=time.time(); s.ask("POST","/v1/login",dict(name=n,password="xx")); return time.time()-t
    a=sum(tm("BOB") for _ in range(4)); b=sum(tm("GHOST%d"%i) for i in range(4)); ok("timing %.2f %.2f"%(a,b),.6<a/b<1.6)
    s.ask("POST","/v1/ping",dict(level=""),T["MIA"],ip); ok("live address",H("live")[1]["online"][0]["address"]==ip)
    id=s.ask("POST","/v1/levels",dict(name="ONE",data=lv()),T["MIA"])[1]["id"]; A="/v1/levels/"+id
    ok("block",H("block",address=ip,hours=5,why="x")[0]==200 and s.ask("GET","/v1/info",f=ip)[0]==403 and H("block",address="127.0.0.1")[0]==400 and H("block",address="::1")[0]==400 and H("block",address="zzz")[0]==400); H("block",address="2001:db8:1:2:3::9"); ok("block home v6",s.ask("GET","/v1/info",f="2001:db8:1:2:ffff::1")[0]==403)
    H("unblock",address=ip); ok("unblock",s.ask("GET","/v1/info",f=ip)[0]==200)
    ap=lambda n,act,**k:H("act_player",name=n,act=act,**k)
    ap("BOB","mute",hours=2); r=s.ask("POST",A+"/comment",dict(text="hi"),T["BOB"]); ok("mute",r[1]["error"]=="muted" and s.ask("POST","/v1/me",dict(status="X"),T["BOB"])[0]==403); ap("BOB","unmute"); ok("unmute",s.ask("POST",A+"/comment",dict(text="hi"),T["BOB"])[0]==200)
    H("set",values=dict(words=["darn","bad thing"])); ok("words",s.ask("POST",A+"/comment",dict(text="oh Darn!"),T["CAT"])[1]["error"]=="blocked_word" and s.ask("POST",A+"/comment",dict(text="darning"),T["CAT"])[0]==200 and s.reg("DARN")[0]==400)
    ap("CAT","ban",hours=1,why="rude"); ok("ban",s.ask("GET","/v1/me",None,T["CAT"])[0]==401 and s.ask("POST","/v1/login",dict(name="CAT",password="good pass 9x"))[1]["message"].endswith("RUDE")); ap("CAT","unban")
    ok("owner safe",ap("BOSS","ban")[0]==403 and ap("BOSS","delete")[0]==403); p=H("reset_password",name="CAT")[1]["password"]; r=s.ask("POST","/v1/login",dict(name="CAT",password=p)); ok("new password",r[0]==200 and s.ask("POST","/v1/login",dict(name="CAT",password="good pass 9x"))[0]==401); T["CAT"]=r[1]["token"]
    ok("rename",H("rename",name="CAT",to="lynx")[1]["name"]=="LYNX" and H("rename",name="LYNX",to="BOB")[0]==409 and s.ask("GET","/v1/me",None,T["CAT"])[1]["name"]=="LYNX" and s.ask("GET","/v1/users/CAT")[0]==404); ap("LYNX","kick"); ok("kick",s.ask("GET","/v1/me",None,T["CAT"])[0]==401)
    ap("BOB","moderator"); ok("mod needs 2fa",s.ask("GET","/v1/owner/players",None,T["BOB"])[1]["error"]=="need_2fa"); ap("BOB","player")
    al=lambda act,**k:H("act_level",id=id,act=act,**k)
    al("hide"); ok("hidden",s.ask("GET",A)[0]==404 and s.ask("GET",A+"/data")[0]==404 and s.ask("POST",A+"/like",dict(v=1),T["BOB"])[0]==404 and s.ask("GET","/v1/levels")[1]["total"]==0 and s.ask("GET",A,None,T["MIA"])[0]==200 and s.ask("GET",A,None,own)[0]==200); al("show"); ok("shown",s.ask("GET",A)[0]==200)
    s.ask("POST",A+"/start",{},T["BOB"]); time.sleep(2.2); s.ask("POST",A+"/score",dict(percent=100,score=50),T["BOB"]); al("rate",face=5); ok("stars",s.ask("GET","/v1/users/BOB")[1]["stars"]==10); s.ask("POST",A+"/like",dict(v=1),T["BOB"])
    al("delete"); ok("deleted",s.ask("GET",A)[0]==404 and s.ask("GET","/v1/users/BOB")[1]["stars"]==0 and H("overview")[1]["used"]==0); r=H("undelete",id=id); ok("undelete",r[0]==200 and s.ask("GET","/v1/users/BOB")[1]["stars"]==10 and s.ask("GET",A+"/data")[0]==200 and s.ask("GET",A)[1]["up"]==1 and H("undelete",id=id)[0]==404)
    al("removerun",player="BOB"); ok("run removed",s.ask("GET","/v1/users/BOB")[1]["stars"]==0); c=H("level",id=id)[1]["talk"]; ok("comments",len(c)==2 and al("uncomment",comment=c[0]["id"])[0]==200 and al("uncomment",comment=99)[0]==404 and H("comments",q="hi")[1]["total"]==1)
    H("set",values=dict(maintenance=True)); ok("maintenance",s.ask("GET","/v1/me",None,T["BOB"])[0]==503 and s.reg("LATE")[0]==503 and s.ask("GET","/v1/me",None,own)[0]==200 and s.ask("GET","/v1/info")[0]==200); H("set",values=dict(maintenance=False))
    ok("ports",H("set",values=dict(port=1))[0]==400 and H("set",values=dict(port=17113+1000))[0]==400)
    s.ask("POST","/v1/duel/find",{},T["BOB"]); s.ask("POST","/v1/duel/find",{},T["MIA"]); d=H("live")[1]["duels"][0]; H("end_duel",id=d["id"]); ok("duel ended",s.ask("POST","/v1/duel/state",{},T["BOB"])[1]["why"]=="STOPPED BY THE SERVER")
    # backup, change, restore, and everything survives the restart
    b=H("backup")[1]["name"]; ap("BOB","delete"); ok("erased",s.ask("GET","/v1/users/BOB")[0]==404 and s.ask("GET",A)[1]["comments"]==0); ok("bad names",H("restore",name="../../etc/passwd")[0]==404 and H("delete_backup",name="../settings.json")[0]==404)
    pid=s.p.pid; H("restore",name=b); time.sleep(3.5); ok("restored",s.p.poll() is None and s.ask("GET","/v1/users/BOB")[0]==200 and s.ask("GET","/v1/me",None,T["BOB"])[0]==200 and s.ask("GET",A)[1]["comments"]==1 and len(H("backups")[1]["backups"])==2)
    for r,_,fs in os.walk(s.dir):
        for f in fs: ok("private "+f,f in ("settings.json","out.txt") or stat.S_IMODE(os.stat(r+"/"+f).st_mode)&0o77==0)
    disk="".join(open(f).read() for f in glob.glob(s.dir+"/*/*.json")+glob.glob(s.dir+"/*.txt")); ok("no secrets on disk","good pass" not in disk and own not in disk and p not in disk)
    s.stop(); json.dump(dict(json.load(open(s.dir+"/settings.json")),openToInternet=True),open(s.dir+"/settings.json","w")); s.start()
    ctx=ssl._create_unverified_context(); c=http.client.HTTPSConnection("127.0.0.1",s.port,context=ctx); c.request("GET","/v1/info",headers={"Connection":"close"}); fp=hashlib.sha256(c.sock.getpeercert(True)).hexdigest().upper(); ok("https",c.getresponse().status==200 and fp==H("settings")[1]["fingerprint"]); ok("plain refused","200" not in s.raw(b"GET /v1/info HTTP/1.1\r\n\r\n"))
    s.stop(); s.start(); ok("same key",H("settings")[1]["fingerprint"]==fp); s.stop()
def versions():
    s=S("py",17118); T={n:s.reg(n)[1]["token"] for n in ("MIA","BOB")}; P=lambda w,b,t,v=None:s.ask("POST","/v1/"+w,b,T[t],v=v)
    for v in ("","1","0.0","0.0.1.2","v0.0.1","0.0.01","-1.0.0","0.0.10000","0.0.1a","0. 0.1","\u0661.0.0".encode().decode("latin1"),"9"*40): ok("bad version "+v,s.ask("GET","/v1/info",v=v)[1].get("error")=="bad_version")
    ok("bad publish",P("levels",dict(name="BAD",data=lv()),"MIA","1.x.0")[0]==400)
    a=P("levels",dict(name="OLD",data=lv()),"MIA")[1]; b=P("levels",dict(name="NEW",data=lv()),"MIA","0.10.0")[1]; ok("stored",(a["version"],b["version"])==("0.0.1","0.10.0"))
    B="levels/"+b["id"]; G=lambda p,v=None:s.ask("GET","/v1/"+p,None,T["BOB"],v=v)
    for v,can in ((None,False),("0.0.1",False),("0.9.9",False),("0.10.0",True),("0.10.1",True),("1.0.0",True)):
        r=[G(B+"/data",v),P(B+"/start",{},"BOB",v),P("duel/host",dict(level=b["id"]),"BOB",v)]; P("duel/leave",{},"BOB"); ok("older game %s %s"%(v,[x[0] for x in r]),all((x[0]==200)==can and (can or x[1]["error"]=="need_update") for x in r)); time.sleep(.2)
    ok("card still opens",G(B)[1]["version"]=="0.10.0" and G(B+"/comments")[0]==200 and G(B+"/board")[0]==200 and [l["version"] for l in G("levels")[1]["levels"]]==["0.10.0","0.0.1"]); ok("old level in new game",G("levels/"+a["id"]+"/data","3.0.0")[0]==200)
    code=P("duel/host",dict(level=b["id"]),"MIA","0.10.0")[1]["code"]; ok("join old",P("duel/join",dict(code=code),"BOB","0.2.0")[1]["error"]=="need_update"); ok("join new",P("duel/join",dict(code=code),"BOB","0.10.0")[1]["phase"]=="ready")
    ok("republish",P("levels",dict(name="OLD",data=lv(),id=a["id"]),"MIA","0.2.0")[1]["version"]=="0.2.0"); ok("hub",s.hub("level",id=b["id"])[1]["version"]=="0.10.0"); time.sleep(1.5)
    f=s.dir+"/levels/"+a["id"]+".json"; s.stop(); o=json.load(open(f)); o["version"]="junk"; json.dump(o,open(f,"w")); s.start(); ok("kept, and broken ones count as oldest",G(B)[1]["version"]=="0.10.0" and G("levels/"+a["id"])[1]["version"]=="0.0.1"); s.stop()
def numbers():
    """The game went from 0.0.12 back to 0.0.1: old levels stay playable, and an old game cannot claim a high number."""
    s=S("py",17128); T={n:s.reg(n)[1]["token"] for n in ("MIA","BOB")}; pub=lambda v=None,**k:s.ask("POST","/v1/levels",dict(name="LVL",data=lv(),**k),T["MIA"],v=v)[1]; a,b,c,d=[pub(v)["id"] for v in ("0.0.12","0.0.5",None,"0.0.7")]; get=lambda i:s.ask("GET","/v1/levels/"+i)[1]["version"]
    s.ask("POST","/v1/levels/"+a+"/like",dict(v=1),T["BOB"]); s.hub("act_level",id=d,act="delete"); time.sleep(1.5)
    h=http.client.HTTPConnection("127.0.0.1",s.port); h.request("POST","/v1/levels",json.dumps(dict(name="OLD GAME",data=lv())),{"Content-Type":"application/json","Authorization":"Bearer "+T["BOB"],"X-Game-Version":"0.0.12","X-Forwarded-For":s.fresh()}); old=json.loads(h.getresponse().read()); ok("the old header says nothing",old["version"]=="0.0.1")
    s.stop(); rec={}
    for f in glob.glob(s.dir+"/levels/*.json"): o=json.load(open(f)); o.pop("numbering"); rec[o["version"]]=o; json.dump(o,open(f,"w"))
    f=s.dir+"/trash/"+d+".json"; o=json.load(open(f)); o["meta"].pop("numbering"); json.dump(o,open(f,"w")); s.start(); time.sleep(.5)
    ok("all 0.0.1",{get(i) for i in (a,b,c)}=={"0.0.1"} and s.ask("GET","/v1/levels/"+a+"/data")[0]==200); n=json.load(open(s.dir+"/levels/"+a+".json")); ok("only the number",{k for k in n if n[k]!=rec["0.0.12"].get(k)}=={"version","numbering"} and n["likes"]); s.hub("undelete",id=d); ok("from the bin",get(d)=="0.0.1")
    B=[x["name"] for x in s.hub("backups")[1]["backups"]]; ok("one backup %s"%B,len(B)==1 and B[0].startswith("before-numbers") and b"0.0.12" in zipfile.ZipFile(s.dir+"/backups/"+B[0]).read("levels/"+a+".json"))
    e=pub("0.0.2")["id"]; ok("a later version counts again",get(e)=="0.0.2" and s.ask("GET","/v1/levels/"+e+"/data")[1]["error"]=="need_update"); time.sleep(1.5); s.stop(); s.start(); ok("and is kept",get(e)=="0.0.2" and get(a)=="0.0.1" and len(s.hub("backups")[1]["backups"])==1); ok("server number",s.hub("overview")[1]["version"]=="0.0.1")
    s.hub("restore",name=B[0]); time.sleep(4); ok("an old backup too",get(a)=="0.0.1"); out=open(s.dir+"/out.txt").read(); ok("no crashes","Traceback" not in out and "ERROR" not in out); s.stop()
def suggest():
    s=S("py",17122); own=boot2fa(s); T={n:s.reg(n)[1]["token"] for n in ("MIA","BOB","CAT","DAN","EVE")}; T["BOSS"]=own; P=lambda w,b,t:s.ask("POST","/v1/"+w,b,T[t]); pub=lambda n,**k:P("levels",dict(dict(name="LVL",data=lv()),**k),n); G=lambda i:s.ask("GET","/v1/levels/"+i)[1]
    for n,x in zip(["BOB"]*5+["DAN"]*4,(6,-2,2.5,"3",True,[1],{},10**30,"")): r=pub(n,suggest=x); ok("refuses %r %s"%(x,r),r[0]==400 and r[1]["error"]=="bad_request")
    c=pub("MIA",suggest=5)[1]; i=c["id"]; ok("stored %s"%c,(c["suggest"],c["face"],c["rated"],c["stars"],c["votes"])==(5,-1,False,0,[0]*6)); ok("in lists",s.ask("GET","/v1/levels")[1]["levels"][0]["suggest"]==5); ok("none",pub("CAT")[1]["suggest"]==-1)
    ok("kept",pub("MIA",id=i)[1]["suggest"]==5); ok("changed",pub("MIA",id=i,suggest=3)[1]["suggest"]==3); ok("cleared",pub("MIA",id=i,suggest=-1)[1]["suggest"]==-1); pub("MIA",id=i,suggest=4)
    P("levels/"+i+"/start",{},"BOB"); P("levels/"+i+"/score",dict(percent=50,score=0),"BOB"); r=P("levels/"+i+"/face",dict(face=1),"BOB"); ok("votes win %s"%(r,),(G(i)["face"],G(i)["suggest"],G(i)["stars"])==(1,4,0)); ok("stars none",s.ask("GET","/v1/users/BOB")[1]["stars"]==0)
    h=s.hub("level",id=i)[1]; ok("hub",h["suggest"]==4 and h["ratedFace"]==-1); ok("accepted",s.hub("act_level",id=i,act="rate",face=4)[0]==200 and (G(i)["face"],G(i)["rated"],G(i)["stars"])==(4,True,8)); ok("creator cannot change a rating",pub("MIA",id=i,suggest=0)[1]["face"]==4)
    time.sleep(1.5); s.stop(); f=s.dir+"/levels/"+i+".json"; ok("saved",json.load(open(f))["suggest"]==0); o=json.load(open(f)); o["suggest"]=99; json.dump(o,open(f,"w")); s.start(); ok("broken file",G(i)["suggest"]==5); s.stop()
def retitle():
    s=S("py",17124); T={n:s.reg(n)[1]["token"] for n in ("MIA","BOB")}; P=lambda w,b,n:s.ask("POST","/v1/"+w,b,T[n]); D=lambda **k:json.dumps(dict(json.loads(lv(song=5)),**k)); pub=lambda d,**k:P("levels",dict(name="LVL",data=d,**k),"MIA"); i=pub(D())[1]["id"]; B="levels/"+i; board=lambda:s.ask("GET","/v1/"+B+"/board")[1]
    P(B+"/start",{},"BOB"); P(B+"/score",dict(percent=50,score=0),"BOB"); full=board(); ok("on the board","BOB" in str(full)); r=pub(D(name="NEW TITLE",by="NEW ARTIST"),id=i); ok("new title",r[1]["songName"]=="NEW TITLE" and r[1]["artist"]=="NEW ARTIST" and "NEW TITLE" in s.ask("GET","/v1/"+B+"/data")[1]["data"]); ok("board stays",board()==full)
    s.hub("act_level",id=i,act="rate",face=3); ok("fine on a rated level",pub(D(name="THIRD",by="X"),id=i)[0]==200 and board()==full); [ok("still different: "+k,pub(D(**{k:v}),id=i)[1].get("error")=="rated") for k,v in dict(bpm=121,offset=.5,song=6).items()]
    s.hub("act_level",id=i,act="rate",face=-1); time.sleep(.1); T["MIA"]=T["MIA"]; r=pub(D(bpm=121),id=i); ok("new speed clears it %s"%r[0],r[0]!=200 or "BOB" not in str(board())); s.stop()
def arrows():
    import server as M; L=M.LevelData; ok("table",sorted(L.GONE)+sorted(L.KEPT)!=[] and sorted([*L.GONE,*L.KEPT])==list(range(30)) and set(L.GONE.values())<=set(L.KEPT))
    J=lambda notes,paces=(),**k:json.dumps(dict(json.loads(lv()),v=2,notes=[x for i,(a,b) in enumerate(notes) for x in (12 if i else 0,a,b)],paces=list(paces),**k)); R=lambda *a,**k:json.loads(L(J(*a,**k)).write())
    a=R([(k,3) for k in range(30)],[x for k in range(30) for x in (k,300)]); kinds,sides=a["notes"][1::3],a["notes"][2::3]; ok("every kind",kinds==[L.GONE.get(k,k) for k in range(30)]); ok("sides",sides==[5 if k==2 else 1 if k in (8,11,27) else 3 for k in range(30)])
    ok("paces",a["paces"][::2]==[k for k in range(30) if k and (k in L.KEPT or L.GONE[k] in (1,3,14,19))]); ok("same again",json.loads(L(json.dumps(a)).write())==a and not L(json.dumps(a)).old and L(J([(5,1)])).old)
    for v,good in ((24,0),(25,1),(400,1),(401,0),(50.5,0)):
        try: L(J([(1,1)],[0,v])); x=1
        except ValueError: x=0
        ok("pace %s"%v,x==good)
    for k in (30,-1,1.5,"1",True,None,[2]):
        try: L(J([(k,1)])); ok("kind %r"%(k,),False)
        except ValueError: ok("kind",True)
    # a server with levels from before: converted once, everything else as it was, and a backup of the old ones
    s=S("py",17125); T={n:s.reg(n)[1]["token"] for n in ("MIA","BOB","CAT")}; P=lambda w,b,n:s.ask("POST","/v1/"+w,b,T[n]); pub=lambda n:P("levels",dict(name="OLD ONE",data=lv(30),suggest=2),n)[1]["id"]; ids=[pub("MIA") for _ in range(3)]; i,plain,gone=ids
    for w,b in (("start",{}),("score",dict(percent=50,score=0)),("like",dict(v=1)),("face",dict(face=3)),("comment",dict(text="NICE"))): P("levels/"+i+"/"+w,b,"BOB")
    s.hub("act_level",id=gone,act="delete"); time.sleep(1.5); s.stop(); old=J([(k%30,k%8) for k in range(60)],[8,150,13,150]); 
    def put(i): f=s.dir+"/levels/"+i+".level"; open(f,"w").write(old); m=s.dir+"/levels/"+i+".json"; o=json.load(open(m)); o["bytes"]=len(old)+512; json.dump(o,open(m,"w"))
    def before():
        put(i); f=s.dir+"/trash/"+gone+".json"; o=json.load(open(f)); o["data"]=old; json.dump(o,open(f,"w")); f=s.dir+"/settings.json"; o=json.load(open(f)); o.pop("arrows"); json.dump(o,open(f,"w")); return json.load(open(s.dir+"/levels/"+i+".json"))
    m=before(); same=open(s.dir+"/levels/"+plain+".level").read(); s.start(); time.sleep(.5); want=L(old).write(); ok("converted",s.ask("GET","/v1/levels/"+i+"/data")[1]["data"]==want!=old); ok("others untouched",open(s.dir+"/levels/"+plain+".level").read()==same)
    n=json.load(open(s.dir+"/levels/"+i+".json")); ok("nothing else changed %s"%[k for k in m if m[k]!=n[k]],{k for k in m if m[k]!=n[k]}<={"bytes"} and n["bytes"]==len(want)+512 and n["likes"] and n["best"] and n["comments"] and n["faces"]); ok("storage right",s.ask("GET","/v1/me",None,T["MIA"])[1]["used"]==n["bytes"]+len(same)+512)
    B=[b["name"] for b in s.hub("backups")[1]["backups"]]; ok("one backup %s"%B,len(B)==1 and B[0].startswith("before-arrows") and zipfile.ZipFile(s.dir+"/backups/"+B[0]).read("levels/"+i+".level").decode()==old); s.hub("undelete",id=gone); ok("from the bin too",s.ask("GET","/v1/levels/"+gone+"/data")[1]["data"]==want); ok("board kept","BOB" in str(s.ask("GET","/v1/levels/"+i+"/board")))
    time.sleep(1.5); s.stop(); s.start(); time.sleep(.5); ok("only once",len(s.hub("backups")[1]["backups"])==1); s.hub("restore",name=B[0]); time.sleep(4); ok("an old backup is converted again",s.ask("GET","/v1/levels/"+i+"/data")[1]["data"]==want); out=open(s.dir+"/out.txt").read(); ok("no crashes","Traceback" not in out and "ERROR" not in out); s.stop()
def hitsleft():
    s=S("py",17126); N="MIA BOB CAT DAN EVE FAY GUS".split(); T={n:s.reg(n)[1]["token"] for n in N}; P=lambda w,b,n:s.ask("POST","/v1/"+w,b,T[n]); i=P("levels",dict(name="LVL",data=lv(20,step=1,hits=5)),"MIA")[1]; ok("length %s"%i["length"],i["length"]<=3); i=i["id"]; B="levels/"+i
    def run(n,**k): P(B+"/start",{},n); return P(B+"/score",k,n)
    def rows(): time.sleep(2.1); return [(x["name"],x["percent"],x["hitsLeft"],x["score"]) for x in s.ask("GET","/v1/"+B+"/board")[1]["rows"]]
    ok("level page",s.ask("GET","/v1/"+B)[1]["hits"]==5); ok("board says it",s.ask("GET","/v1/"+B+"/board")[1]["hits"]==5 and "hits" not in s.ask("GET","/v1/stars")[1]); P(B+"/start",{},"BOB")
    for v in (6,-1,2.5,"3",True,[1],{},10**20,20): r=P(B+"/score",dict(percent=100,score=5,hitsLeft=v),"BOB"); ok("refuses %r %s"%(v,r),r[0]==400 and r[1]["error"]=="bad_score")
    ok("the run still counts after",P(B+"/score",dict(percent=100,score=900,hitsLeft=2),"BOB")[0]==200); run("CAT",percent=100,score=100,hitsLeft=5); run("DAN",percent=100,score=9000); run("EVE",percent=99,score=9999,hitsLeft=5); run("FAY",percent=100,score=901,hitsLeft=2); run("GUS",percent=100,score=901,hitsLeft=2)
    want=[("CAT",100,5,100),("FAY",100,2,901),("GUS",100,2,901),("BOB",100,2,900),("DAN",100,-1,9000),("EVE",99,5,9999)]; g=rows(); ok("order %s"%g,g==want)
    run("CAT",percent=100,score=8000,hitsLeft=4); run("CAT",percent=100,score=8000); run("DAN",percent=100,score=10,hitsLeft=0); r=run("BOB",percent=100,score=1,hitsLeft=3); ok("rank said",r[1]["myRank"]==2); g=rows(); ok("best run kept the same way %s"%g,g==[want[0],("BOB",100,3,1),want[1],want[2],("DAN",100,0,10),want[5]]); ok("mine",s.ask("GET","/v1/"+B+"/board",None,T["EVE"])[1]["mine"]["hitsLeft"]==5)
    # scores from before: kept, under the ones that say it
    time.sleep(9); s.stop(); f=s.dir+"/levels/"+i+".json"; o=json.load(open(f)); o.pop("hits"); [b.pop("hitsLeft") for b in o["best"].values()]; json.dump(o,open(f,"w")); s.start(); g=rows(); ok("old scores kept %s"%g,len(g)==6 and all(x[2]==-1 for x in g) and [x[0] for x in g]==["FAY","GUS","CAT","DAN","BOB","EVE"]); ok("limit still known",run("MIA",percent=100,score=1,hitsLeft=6)[0]==400 and run("MIA",percent=100,score=1,hitsLeft=5)[1]["myRank"]==1)
    ok("hub",s.hub("level",id=i)[1]["board"][0]["hitsLeft"]==5); P("levels",dict(name="LVL",data=lv(20,step=1,hits=9),id=i),"MIA"); ok("more misses is another level",rows()==[] and s.ask("GET","/v1/"+B)[1]["hits"]==9); out=open(s.dir+"/out.txt").read(); ok("no crashes","Traceback" not in out); s.stop()
def dual():
    import server as M; L=M.LevelData
    def J(duals=(24,1,48,0),second=(2,4),n=12,v=3,**k):
        o=json.loads(lv(n)); o.update(v=v,rate=100,paces=[],**k); o["duals"]=duals if isinstance(duals,(str,dict)) else list(duals); o["second"]=second if isinstance(second,(str,dict)) else list(second); return json.dumps(o)
    def why(x):
        try: L(x); return ""
        except ValueError as e: return str(e)
    a=json.loads(L(J()).write()); ok("keys %s"%list(a),list(a)[-8:]==["notes","rate","paces","duals","second","back","tint","light","ring"][-8:] and a["v"]==3 and a["duals"]==[24,1,48,0] and a["second"]==[2,4]); ok("same again",L(json.dumps(a)).write()==L(J()).write()); ok("no looks",list(json.loads(L(J()).write(False)))[-4:]==["rate","paces","duals","second"])
    for n,x in dict(none=J(()),odd=J((1,)),many=J([1,1]*201),late=J((58000,1)),zero=J((0,1,0,0)),two=J((0,2)),minus=J((-1,1)),half=J((.5,1)),true=J((True,1)),text=J("ab"),order=J(second=(4,2)),twice=J(second=(2,2)),past=J(second=(12,)),below=J(second=(-1,)),half2=J(second=(2.5,)),huge=J((10**12,1))).items(): ok("refuses %s: %s"%(n,why(x)),why(x)=="BROKEN ARROW")
    for n,x in dict(before=J(second=(1,)),after=J(second=(6,)),off=J((0,0),(3,))).items(): ok("outside "+n,why(x)=="PLAYER 2 ARROW OUTSIDE A DUAL PART")
    ok("edges",why(J(second=(2,5)))=="" and why(J([1,1]*200,()))=="" and why(J((0,1),range(12)))=="" and why(J((57600,1),()))=="" and why(J(v=4))=="MADE BY A NEWER GAME")
    w=json.dumps(dict(json.loads(J((0,1),[2*i+1 for i in range(13)],26)),notes=[x for i in range(26) for x in (0 if i==0 else 1,0,0)])); ok("24 a second for both together",why(w)=="TOO MANY ARROWS AT ONCE")
    m=dict(json.loads(J((0,1),(0,3))),notes=[0,0,5, 0,0,1, 12,0,3, 0,0,3, 0,2,1],paces=[0,150,1,150]); m["notes"][1]=1; b=json.loads(L(json.dumps(m)).write()); ok("sorted, player 1 first %s"%b,b["notes"]==[0,0,1,0,1,5,12,0,3,0,1,3,0,0,3] and b["second"]==[1,4] and b["paces"]==[1,150]); ok("v2 ignores it","duals" not in json.loads(L(J(v=2,back=1)).write()))
    s=S("py",17127); T={n:s.reg(n)[1]["token"] for n in ("MIA","BOB")}; P=lambda w,b_,n:s.ask("POST","/v1/"+w,b_,T[n]); pub=lambda d,**k:P("levels",dict(name="TWO",data=d,**k),"MIA"); p=pub(lv(12))[1]; c=pub(J())[1]; i=c["id"]; B="levels/"+i; ok("card",c["dual"] is True and p["dual"] is False and sorted(x["dual"] for x in s.ask("GET","/v1/levels")[1]["levels"])==[False,True] and s.ask("GET","/v1/"+B)[1]["dual"]); ok("text kept",s.ask("GET","/v1/"+B+"/data")[1]["data"]==L(J()).write())
    ok("words",pub(J(second=(1,)))[1]["message"]=="THAT LEVEL WILL NOT WORK: PLAYER 2 ARROW OUTSIDE A DUAL PART."); run=lambda: (P(B+"/start",{},"BOB"),P(B+"/score",dict(percent=50,score=1,hitsLeft=0),"BOB")); board=lambda:len(s.ask("GET","/v1/"+B+"/board")[1]["rows"])
    run(); ok("looks keep the board",pub(J(tint=3),id=i)[0]==200 and board()==1); pub(J(second=(2,3)),id=i); time.sleep(2.1); ok("another player 2 arrow clears it",board()==0); run(); time.sleep(2.1); ok("counted",board()==1); time.sleep(.1); s.hub("act_level",id=i,act="rate",face=3); ok("rated: triggers are locked",pub(J((24,1,60,0)),id=i)[1].get("error")=="rated"); s.hub("act_level",id=i,act="rate",face=-1)
    time.sleep(1.5); s.stop(); s.start(); ok("after restart",s.ask("GET","/v1/"+B)[1]["dual"] is True and s.hub("level",id=i)[1]["dual"] is True); s.stop()
def points():
    s=S("py",17123); T={n:s.reg(n)[1]["token"] for n in ("MIA","BOB","CAT","DAN")}; P=lambda w,b,n:s.ask("POST","/v1/"+w,b,T[n]); H=[]
    for i in range(3):
        b=struct.pack("<4sI4s4sIHHIIHH4sI",b"RIFF",16036,b"WAVE",b"fmt ",16,1,1,8000,8000,1,8,b"data",16000)+os.urandom(16000); h=hashlib.sha256(b).hexdigest(); H.append(h); P("songs",dict(sha=h,bytes=len(b),type="wav",title="TUNE %d"%i,artist="KAIRO"),"MIA"); c=http.client.HTTPConnection("127.0.0.1",s.port); c.request("POST","/v1/songs/data",b,{"Authorization":"Bearer "+T["MIA"],"X-Forwarded-For":s.fresh()}); c.getresponse().read(); time.sleep(.01)
    def lev(n,k): o=json.loads(lv()); o.update(v=2,tune="",song=0,sha=H[k]); r=P("levels",dict(name="LVL",data=json.dumps(o)),n); assert r[0]==200,r; return r[1]["id"]
    L=lambda q,wait=True:[(x["title"][-1],x["points"],x["uses"]) for x in s.ask("GET","/v1/songs"+q)[1]["songs"]]
    ok("ties: newest first",L("?q=tune")==[("2",0,0),("1",0,0),("0",0,0)]==L("?tab=used")); a=lev("BOB",0); b=lev("CAT",0); many=[lev("DAN",1) for _ in range(5)]
    want=[("0",2,2),("1",1,5),("2",0,0)]; ok("players count, not levels %s"%L("?q=tune"),L("?q=tune")==want==L("?tab=used")==L("?tab=recent&q=kairo")); ok("newest without a search",[x[0] for x in L("")]==["2","1","0"]==[x[0] for x in L("?tab=recent")])
    for i in many[:4]: P("levels/"+i+"/delete",{},"DAN")
    ok("one level left keeps the point",L("?tab=used")[1]==("1",1,1)); P("levels/"+many[4]+"/delete",{},"DAN"); ok("the last one drops it",L("?tab=used")==[("0",2,2),("2",0,0),("1",0,0)])
    s.hub("act_level",id=a,act="hide"); ok("taken down",s.ask("GET","/v1/songs/"+H[0])[1]["points"]==1); s.hub("act_level",id=a,act="show"); lev("CAT",2); ok("hub",[x["points"] for x in s.hub("songs",sort="points")[1]["rows"]][1:]==[1,0] and s.hub("songs")[1]["rows"][0]["title"]=="TUNE 2"); s.hub("act_player",name="CAT",act="delete"); ok("deleted player %s"%L("?tab=used"),sum(x[1] for x in L("?tab=used"))==1); s.stop()
def songs():
    s=S("py",17120); own=boot2fa(s); T={n:s.reg(n)[1]["token"] for n in "MIA BOB CAT DAN EVE FAY GUS HAL IVY JAN KIT LEO MAX".split()}; T["BOSS"]=own
    F={f:open(ROOT+"/tests/audio/"+f,"rb").read() for f in os.listdir(ROOT+"/tests/audio")}; sha=lambda b:hashlib.sha256(b).hexdigest(); e=lambda r:r[1].get("error")
    P=lambda w,b,t:s.ask("POST","/v1/"+w,b,T.get(t)); G=lambda w,t=None,**k:s.ask("GET","/v1/"+w,None,T.get(t),**k); disk=lambda:sorted(f for f in os.listdir(s.dir+"/songs")); used=lambda n:G("me",n)[1]["used"]
    def level(n,song=0,sh=None,name="WITH SONG",want=200,**k):
        o=json.loads(lv(song=1)); o.update(v=2,song=song); 
        if sh: o["sha"]=sh
        r=P("levels",dict(name=name,data=json.dumps(o),**k),n); assert r[0]==want,r; return r[1]["id"] if want==200 else r
    def offer(n,b,ty="mp3",**k): return P("songs",dict(dict(sha=sha(b),bytes=len(b),type=ty,rights="artist",note="KAIRO SAID YES",title="NEON HARBOR",artist="KAIRO",song=0),**k),n)
    def send(n,b,f=None):
        c=http.client.HTTPConnection("127.0.0.1",s.port,timeout=20); c.request("POST","/v1/songs/data",b,{"X-Forwarded-For":f or s.fresh(),"Content-Type":"application/octet-stream","Authorization":"Bearer "+T.get(n,"x"*40)}); r=c.getresponse(); x=r.status,json.loads(r.read()); c.close(); return x
    def share(n,b,ty="mp3",**k): r=offer(n,b,ty,**k); return send(n,b) if r[1].get("send") else r
    tagged=lambda b,i:b"ID3\4\0\0\0\0\0\x0a"+(b"%d"%i).ljust(10,b"x")+b      # the same music with other tags
    mp3,low,ogg,wav,vbr=(F[x] for x in ("a.mp3","low.mp3","a.ogg","a.wav","vbr.mp3")); part=lambda b,i:b[:len(b)//2-len(b)//2%4+i*417]      # shorter, so other music
    i=G("info")[1]; ok("info",i["songs"] is True and i["songMb"]==50 and G("me","MIA")[1]["limit"]==50<<20)
    # upload, listen, reuse
    ok("first asks",offer("MIA",mp3)==(200,{"send":True})); r=send("MIA",mp3); c=r[1].get("song",{}); ok("sent %s"%(r,),r[1]["have"] is False and (c["sha"],c["bytes"],c["type"],c["title"],c["artist"],c["by"],c["uses"],c["seconds"])==(sha(mp3),len(mp3),"mp3","NEON HARBOR","KAIRO","MIA",0,30.07)); ok("counted once",used("MIA")==len(mp3)); ok("ticket is used up",e(send("MIA",mp3))=="not_asked")
    r=offer("BOB",mp3,title="MY SONG"); ok("exact copy",r[1]["have"] and r[1]["song"]["title"]=="NEON HARBOR" and used("BOB")==0); r=share("BOB",tagged(mp3,1)); ok("same music, other tags %s"%(r,),r[1]["have"] and r[1]["song"]["sha"]==sha(mp3) and used("BOB")==0 and disk()==[sha(mp3)+".mp3"])
    r=P("songs",dict(sha=sha(mp3),bytes=5000,type="mp3",title="AB",artist="B",rights="own",song=0),"BOB"); ok("wrong size for a known file",e(r)=="bad_song")
    for n,x,ty in (("CAT",vbr,"mp3"),("CAT",ogg,"ogg"),("DAN",wav,"wav")): r=share(n,x,ty,title="SONG "+ty,rights="licence",note="CC BY 4.0"); ok("takes "+ty,r[0]==200 and r[1]["song"]["credit"]=="CC BY 4.0" and G("songs/"+sha(x)+"/file",raw=True)[1]==x)
    for x,a in ((mp3,1000),(ogg,1000),(wav,1000)): q=G("songs/"+sha(x)+"/clip",raw=True); ok("clip",q[0]==200 and a<len(q[1])<=len(x))
    ok("clip of a wav",G("songs/"+sha(wav)+"/clip",raw=True)[1][:4]==b"RIFF")
    b=level("BOB",0,sha(mp3)); c=G("levels/"+b)[1]; ok("reused",c["file"]["sha"]==sha(mp3) and (c["songName"],c["artist"],c["song"])==("NEON HARBOR","KAIRO",0) and used("BOB")<3000 and used("MIA")==len(mp3)); d=json.loads(G("levels/"+b+"/data")[1]["data"]); ok("level text",list(d)[:5]==["v","tune","song","sha","name"] and d["v"]==2 and d["name"]=="NEON HARBOR"); ok("next player gets it",G("levels/"+b+"/song",raw=True)[1]==mp3)
    # browser
    L=lambda q,t=None:[x["title"] for x in G("songs"+q,t)[1]["songs"]]; ok("recent",L("")[-1]=="NEON HARBOR" and len(L(""))==4); ok("most used",L("?tab=used")[0]=="NEON HARBOR"); ok("search",L("?q=neon")==["NEON HARBOR"] and len(L("?q=kairo"))==4 and L("?q=mia")==["NEON HARBOR"] and L("?q=zzz")==[] and len(L("?by=CAT"))==2); ok("mine",len(L("?tab=mine","CAT"))==2 and G("songs?tab=mine")[0]==401); r=G("songs/"+sha(mp3),"MIA")[1]; ok("details",r["mine"] and r["uses"]==1 and r["levels"][0]["id"]==b); ok("odd pages",G("songs?page=-5")[0]==200 and G("songs?page=x&tab=%00&q="+"%ff"*50)[0]==200 and G("songs?page=99999")[1]["songs"]==[]); ok("odd paths",all(G("songs/"+x)[0]==404 for x in ("..","a","a/b/c",sha(mp3)+"/x",sha(mp3)+"/file/x",sha(mp3).upper(),"%2e%2e%2f")))
    # what a level may say
    for n,x in dict(none=None,short="ab",upper=sha(mp3).upper(),path="../"*21+"a",num=5,longer=sha(mp3)+"\n").items(): ok("level sha "+n,level("HAL",0,x,want=400)[1]["error"]=="bad_level")
    ok("unknown song",e(level("EVE",0,"0"*64,want=404))=="no_song"); ok("built-in ignores it","sha" not in json.loads(G("levels/"+P("levels",dict(name="TUNE",data=lv(sha=sha(mp3))),"EVE")[1]["id"]+"/data")[1]["data"]))
    # refusals
    for n,k in dict(oddrights=dict(rights="maybe"),nonote=dict(note=""),shortnote=dict(note=" a "),listnote=dict(note=[1])).items(): ok("rights "+n,e(offer("DAN",low,**k))=="bad_rights")
    for n,k in dict(sha1=dict(sha="A"*64),sha2=dict(sha="../../etc"),sha3=dict(sha=5),tiny=dict(bytes=5),minus=dict(bytes=-1),text=dict(bytes="x"),kind=dict(type="exe"),kind2=dict(type=None)).items(): ok("offer "+n,e(offer("DAN",low,**k))=="bad_song")
    for n,k in dict(notitle=dict(title=""),noartist=dict(artist=None),number=dict(song=-1),big=dict(song=10**9)).items(): ok("title "+n,e(offer("DAN",low,**k))=="bad_title")
    r=P("songs",dict(sha=sha(low),bytes=len(low),type="mp3",title="PLAIN",artist="ME"),"FAY"); r=send("FAY",low) if r[1].get("send") else r; ok("no reason needed %s"%(r,),r[1]["song"]["rights"]=="publisher" and r[1]["song"]["credit"]==""); q=s.hub("songs",q="PLAIN")[1]["rows"][0]; ok("recorded",q["by"]=="FAY" and q["rights"]=="publisher" and q["at"]>1e12); P("songs/"+sha(low)+"/delete",{},"FAY"); ok("publisher said",offer("FAY",low,rights="publisher",note="")[1]=={"send":True})
    ok("own needs no note",offer("FAY",low,rights="own",note="")[1]=={"send":True}); ok("size must match",e(send("FAY",low+b"x"))=="bad_song"); ok("hash must match",e(send("FAY",low[:-1]+b"\1"))=="bad_song" and not [f for f in disk() if f.endswith("part")]); ok("a failed one needs asking again",e(send("FAY",low))=="not_asked"); ok("not signed in",send("NOBODY",low)[0]==401 and s.ask("POST","/v1/songs",{})[0]==401)
    s.hub("set",values=dict(words=["badword"])); ok("words",offer("FAY",low,note="BADWORD SAID YES")[0]==400 and offer("FAY",low,title="BADWORD")[0]==400); s.hub("act_player",name="FAY",act="mute",hours=1); ok("muted",e(offer("FAY",low))=="muted")
    before=disk()
    for n,x,ty in (("opus",F["opus.ogg"],"ogg"),("page",b"<html><script>alert(1)</script>"+b" "*3000,"mp3"),("zip",b"PK\3\4"+os.urandom(5000),"mp3"),("noise",os.urandom(90000),"mp3"),("hidden",low[:40000]+b"MZ"+os.urandom(60000)+low[40000:],"mp3"),("tail",low+os.urandom(400000),"mp3"),("cut wav",wav[:-5000],"wav"),("cut ogg",ogg[:-50],"ogg"),("wrong kind",low,"wav"),("bad tag",b"ID3\4\0\0\xff\xff\xff\xff"+low,"mp3"),("long tag",b"ID3\4\0\0\x7f\x7f\x7f\x7f"+low,"mp3"),
        ("wav no data",b"RIFF\0\0\0\0WAVEfmt \x10\0\0\0"+struct.pack("<HHIIHH",1,1,8000,8000,1,8)+b"junk"+struct.pack("<I",4000)+b"x"*4000,"wav"),("wav align 0",b"RIFF\0\0\0\0WAVEfmt \x10\0\0\0"+struct.pack("<HHIIHH",1,1,8000,8000,0,8)+b"data"+struct.pack("<I",16000)+b"x"*16000,"wav"),("hours",(low[4198:]*200)[:12000000],"mp3")): r=share("GUS",x,ty); ok("refuses %s %s"%(n,r),r[0]==400 and e(r)=="bad_song")
    ok("nothing left behind",disk()==before and used("GUS")==0)
    # storage: 50 MB in all, no other limit; checked before and while it arrives
    s.hub("act_player",name="HAL",act="limit",mb=1); r=offer("HAL",mp3,sha="3"*64); ok("no room for it %s"%(r,),e(r)=="no_room" and "MB LEFT" in r[1]["message"]); ok("a reused one costs nothing",share("HAL",mp3)[0]==200 and used("HAL")==0); ok("fits",share("HAL",low)[0]==200 and used("HAL")==len(low))
    r=offer("IVY",low,bytes=51<<20,sha="1"*64); ok("51 MB %s"%(r,),e(r) in ("too_big","no_room")); ok("50 MB, whole",offer("IVY",low,bytes=50<<20,sha="1"*64)[1]=={"send":True}); ok("over by one",e(offer("IVY",low,bytes=(50<<20)+1,sha="1"*64)) in ("too_big","no_room")); ok("raw over",s.raw(b"POST /v1/songs/data HTTP/1.1\r\nContent-Length: 52428801\r\n\r\n")[9:12]=="413"); ok("chunked",s.raw(b"POST /v1/songs/data HTTP/1.1\r\nTransfer-Encoding: chunked\r\n\r\n")[9:10]=="4"); ok("old route is gone",s.ask("POST","/v1/levels/"+b+"/songdata",{},T["BOB"])[0]==404)
    many=[share("IVY",(wav[:36]+b"data"+struct.pack("<I",20000+4*k)+wav[78:78+20000+4*k])if 0 else struct.pack("<4sI4s4sIHHIIHH4sI",b"RIFF",36+16000,b"WAVE",b"fmt ",16,1,1,8000,8000,1,8,b"data",16000)+os.urandom(16000),"wav",title="N %d"%k)[0] for k in range(15)]; ok("many small songs %s"%many,many==[200]*15); ok("pages",G("songs")[1]["size"]==8 and len(L("?page=1"))==8)
    s.hub("set",values=dict(serverMb=1)); ok("server full",e(offer("JAN",low+b"\0"*100))=="server_full"); s.hub("set",values=dict(serverMb=1024)); s.hub("set",values=dict(songs=False)); ok("closed",e(offer("JAN",vbr[:60000]))=="songs_closed" and G("songs")[1]["total"]>5); s.hub("set",values=dict(songs=True))
    x=part(mp3,1); ok("offer",offer("JAN",x)[1]=={"send":True}); s.hub("act_player",name="JAN",act="ban",hours=1,why="x"); r=send("JAN",x); ok("banned between %s"%(r,),r[0] in (401,403)); s.hub("act_player",name="JAN",act="unban"); T["JAN"]=s.ask("POST","/v1/login",dict(name="JAN",password="good pass 9x"))[1]["token"]
    # floods
    big=os.urandom(4<<20); ok("early refusal heard",e(send("KIT",big))=="not_asked"); offer("JAN",x); c=socket.create_connection(("127.0.0.1",s.port)); c.sendall(("POST /v1/songs/data HTTP/1.1\r\nX-Forwarded-For: 10.9.9.9\r\nAuthorization: Bearer %s\r\nContent-Length: %d\r\n\r\n"%(T["JAN"],len(x))).encode()+x[:9000]); time.sleep(.3); ok("half song has no name",[f for f in disk() if f.endswith("part")]); offer("JAN",x); ok("one at a time",e(send("JAN",x))=="busy"); c.close(); time.sleep(.4); ok("gone when they leave",not [f for f in disk() if f.endswith("part")]); ok("then it works",send("JAN",x)[0]==200)
    hold=[]
    for n in ("KIT","LEO","MAX"): offer(n,low,sha="2"*64,bytes=30<<20); c=socket.create_connection(("127.0.0.1",s.port)); c.sendall(("POST /v1/songs/data HTTP/1.1\r\nX-Forwarded-For: 10.9.9.8\r\nAuthorization: Bearer %s\r\nContent-Length: %d\r\n\r\n"%(T[n],30<<20)).encode()+b"x"*5000); hold.append(c)
    time.sleep(.3); y=part(mp3,2); offer("EVE",y); ok("3 from one address",e(send("EVE",y,"10.9.9.8"))=="busy"); ok("others get in",send("EVE",y)[0]==200); [c.close() for c in hold]; time.sleep(.3)
    k=0
    for n in ("KIT","LEO","MAX","KIT","LEO","MAX","KIT","LEO"):
        offer(n,low,sha="2"*64,bytes=45<<20); c=socket.create_connection(("127.0.0.1",s.port)); c.settimeout(.4); c.sendall(("POST /v1/songs/data HTTP/1.1\r\nX-Forwarded-For: 10.9.9.8\r\nAuthorization: Bearer %s\r\nContent-Length: %d\r\n\r\n"%(T[n],45<<20)).encode())
        try: k+=b"slow_down" in c.recv(999)
        except OSError: pass
        c.close(); time.sleep(.1)
    ok("300 MB from one address, then wait",k>=3); ok("20 tries",[e(offer("KIT",low,sha="%064x"%i)) for i in range(24)][-1]=="slow_down")
    ok("downloads slow down",[G("songs/"+sha(low)+"/file",raw=True,f="10.8.8.8")[0] for _ in range(14)].count(429)>=1); [G("songs/"+sha(low)+"/clip",raw=True,f="10.8.8.7") for _ in range(3)]
    # Newgrounds levels, deleting, moving
    n1=level("BOB",101); ok("attach",P("levels/"+n1+"/song",dict(sha=sha(mp3)),"BOB")[1]["file"]["sha"]==sha(mp3)); ok("attach refusals",e(P("levels/"+n1+"/song",dict(sha=sha(mp3)),"MIA"))=="not_allowed" and e(P("levels/"+n1+"/song",dict(sha=[1]),"BOB"))=="no_song" and e(P("levels/"+b+"/song",dict(sha=sha(ogg)),"BOB"))=="bad_song"); ok("take off",P("levels/"+n1+"/unsong",{},"BOB")[1]["file"] is None and e(P("levels/"+b+"/unsong",{},"BOB"))=="bad_song"); P("levels/"+n1+"/song",dict(sha=sha(mp3)),"BOB")
    ok("not my song",e(P("songs/"+sha(mp3)+"/delete",{},"BOB"))=="not_allowed"); r=P("songs/"+sha(mp3)+"/delete",{},"MIA"); ok("deleted but kept",r[1]=={"ok":True,"levels":2} and used("MIA")==len(mp3) and "NEON HARBOR" not in L("?q=neon&by=MIA")); ok("levels still work",G("levels/"+b+"/song",raw=True)[1]==mp3 and G("songs/"+sha(mp3))[0]==404); ok("nobody new can pick it",e(level("CAT",0,sha(mp3),want=404))=="no_song"); ok("may change the level",level("BOB",0,sha(mp3),id=b)==b)
    P("levels/"+n1+"/delete",{},"BOB"); r=share("CAT",mp3,title="AGAIN",rights="own",note=""); ok("uploaded again by another: theirs now",r[1]["have"] and r[1]["song"]["by"]=="CAT" and r[1]["song"]["title"]=="AGAIN" and used("MIA")==0 and used("CAT")>len(mp3)); P("songs/"+sha(mp3)+"/delete",{},"CAT"); s.hub("act_level",id=b,act="delete"); ok("waits in the bin",sha(mp3)+".mp3" in disk()); s.hub("undelete",id=b); ok("back with its song",G("levels/"+b)[1]["file"]); P("levels/"+b+"/delete",{},"BOB"); ok("gone with its last level",sha(mp3)+".mp3" not in disk() and used("CAT")==len(vbr)+len(ogg))
    q=level("BOB",0,sha(wav)); s.hub("act_player",name="DAN",act="delete"); ok("uploader's account deleted",G("levels/"+q+"/song",raw=True)[1]==wav and G("songs/"+sha(wav))[0]==404 and s.hub("songs",q="SONG WAV")[1]["rows"][0]["by"]==""); level("BOB",0,sha(ogg),id=q); ok("then gone",sha(wav)+".wav" not in disk())
    # hub: remove, block
    r=s.hub("songs",q="cc by")[1]; ok("hub list",len(r["rows"])==2 and r["rows"][0]["note"]=="CC BY 4.0"); ok("remove",s.hub("act_song",sha=sha(ogg))[1]=={"ok":True,"levels":1} and G("levels/"+q)[1]["file"] is None and G("levels/"+q)[0]==200 and s.hub("act_song",sha=sha(ogg))[0]==404 and used("CAT")==len(vbr)); ok("pick another",level("BOB",0,sha(vbr),id=q)==q)
    n2=level("MAX",707); P("levels/"+n2+"/song",dict(sha=sha(vbr)),"MAX"); z=part(mp3,3); share("EVE",z,song=707,title="TWIN"); ok("block",s.hub("act_song",sha=sha(vbr),block=True,why="ARTIST ASKED")[1]["levels"]==2); ok("same number goes too",sha(z)+".mp3" not in disk()); ok("blocked file",e(offer("MAX",vbr))=="song_blocked"); r=share("MAX",tagged(vbr,3)); ok("blocked with other tags %s"%(r,),e(r)=="song_blocked"); ok("blocked number",e(offer("MAX",part(mp3,4),song=707))=="song_blocked")
    for n,b_ in enumerate(({"sha":5},{"sha":None,"block":1},{"id":[]},{"q":5},{"page":-1},{"q":"x"*9000})):
        for w in ("songs","act_song","unblock_song"): ok("hub fuzz %s %d"%(w,n),s.hub(w,**b_)[0]<500)
    # versions, maintenance, files
    v=s.ask("POST","/v1/levels",dict(name="NEW",data=json.dumps(dict(json.loads(lv(song=1)),v=2,song=0,sha=sha(low)))),T["LEO"],v="0.5.0")[1]["id"]; ok("older game",e(G("levels/"+v+"/song"))=="need_update" and G("levels/"+v+"/song",raw=True,v="0.5.0")[1]==low); s.hub("set",values=dict(maintenance=True)); ok("maintenance",G("songs")[0]==503 and send("JAN",low)[0]==503); s.hub("set",values=dict(maintenance=False)); ok("private files",all(stat.S_IMODE(os.stat(s.dir+"/"+d+"/"+f).st_mode)==0o600 for d in ("songs","tracks") for f in os.listdir(s.dir+"/"+d)))
    # restart, and going back to a backup from before a song
    time.sleep(1.5); uh=used("HAL"); s.stop(); open(s.dir+"/songs/"+"0"*16+".part","w").write("x"); s.start(); ok("kept after restart",used("HAL")==uh and G("songs/"+sha(low))[1]["uses"]==1 and G("levels/"+v,v="1.0.0")[1]["file"] and not [f for f in disk() if f.endswith("part")])
    s.hub("backup"); name=s.hub("backups")[1]["backups"][0]["name"]; w=part(mp3,5); share("MAX",w); time.sleep(1.5); s.hub("restore",name=name); time.sleep(3.5); ok("restored",e(G("songs/"+sha(w)))=="no_song" and sha(w)+".mp3.old" in disk() and G("levels/"+v)[1]["file"]); ok("blocks survive",e(offer("LEO",vbr))=="song_blocked"); back=[b["name"] for b in s.hub("backups")[1]["backups"] if b["name"].startswith("before-restore")][0]; s.hub("restore",name=back); time.sleep(3.5); ok("and undone",G("songs/"+sha(w))[0]==200 and sha(w)+".mp3" in disk())
    s.hub("stop"); time.sleep(2); ok("unblock",True); s.start(); [s.hub("unblock_song",id=x["id"]) for x in s.hub("songs")[1]["blocks"]]; ok("unblocked",offer("LEO",vbr)[1]=={"send":True})
    s.p.stdin.write("songs\nsongs off\nremovesong 999999999\nremovesong %s\nyes\n"%sha(w)[:8]); s.p.stdin.flush(); time.sleep(.8); out=open(s.dir+"/out.txt").read(); ok("console words","No song starts with 999999999" in out and G("info")[1]["songs"] is False and G("songs/"+sha(w))[0]==404); ok("no crashes","Traceback" not in out and "ERROR" not in out); s.stop()
def fromold():
    """Data of server 1.2: a song that belonged to a level, and the old storage limit."""
    s=S("py",17121); t=s.reg("MIA")[1]["token"]; low=open(ROOT+"/tests/audio/low.mp3","rb").read(); h=hashlib.sha256(low).hexdigest(); id=s.ask("POST","/v1/levels",dict(name="OLD",data=lv(song=5)),t)[1]["id"]; time.sleep(1.5); s.stop()
    o=json.load(open(s.dir+"/settings.json")); del o["limits"]; o.update(playerMb=20,songMb=15); json.dump(o,open(s.dir+"/settings.json","w")); f=s.dir+"/levels/"+id+".json"; o=json.load(open(f)); o.update(songFile=h,rights=dict(rights="artist",note="KAIRO",who="MIA",at=5)); json.dump(o,open(f,"w")); open(s.dir+"/songs/"+h+".mp3","wb").write(low); shutil.rmtree(s.dir+"/tracks"); s.start()
    me=s.ask("GET","/v1/me",None,t)[1]; ok("old song kept, not in the browser",s.ask("GET","/v1/levels/"+id+"/song",raw=True)[1]==low and s.ask("GET","/v1/songs")[1]["total"]==0 and me["used"]>len(low)); ok("50 MB now",me["limit"]==50<<20); s.hub("set",values=dict(playerMb=20)); time.sleep(1.5); s.stop(); s.start(); me=s.ask("GET","/v1/me",None,t)[1]; ok("20 stays when chosen",me["limit"]==20<<20 and me["used"]>len(low) and s.ask("GET","/v1/levels/"+id)[1]["file"]); s.stop()
def oldserver():
    if not os.path.exists(os.path.expanduser("~/cs/out/ArrowythmServer.dll")): return print("skipped: the old C# server is not here")
    c=S("cs",17114,openToInternet=False); own=c.reg("BOSS",c.code())[1]["token"]; mia=c.reg("MIA")[1]["token"]; id=c.ask("POST","/v1/levels",dict(name="OLD ONE",data=lv(30,v=2,rate=80)),mia)[1]["id"]; c.ask("POST","/v1/levels/"+id+"/comment",dict(text="nice"),own); time.sleep(11); want=c.ask("GET","/v1/levels/"+id)[1]; data=c.ask("GET","/v1/levels/"+id+"/data")[1]["data"]; c.stop()
    o=json.load(open(c.dir+"/settings.json")); o["openToInternet"]=True; json.dump(o,open(c.dir+"/settings.json","w")); c.start(); ctx=ssl._create_unverified_context(); k=ctx.wrap_socket(socket.create_connection(("127.0.0.1",c.port))); fp=hashlib.sha256(k.getpeercert(True)).hexdigest().upper(); k.close(); c.stop()
    before={f:open(f,"rb").read() for f in glob.glob(c.dir+"/*/*")}
    s=S("py",17115); s.reg("TEMP"); s.p.stdin.write("import "+c.dir+"\nyes\n"); s.p.stdin.flush(); time.sleep(4)
    st=json.load(open(s.dir+"/settings.json")); ctx=ssl._create_unverified_context(); s.port=st["port"]; 
    k=ctx.wrap_socket(socket.create_connection(("127.0.0.1",s.port))); ok("pinned key kept",hashlib.sha256(k.getpeercert(True)).hexdigest().upper()==fp); k.close(); s.stop()
    st["openToInternet"]=False; json.dump(st,open(s.dir+"/settings.json","w")); s.start(); got=s.ask("GET","/v1/levels/"+id)[1]; want["downloads"]+=0; ok("level same %s %s"%(got,want),{k:v for k,v in got.items() if k not in ("downloads","version","file","suggest","hits","dual")}=={k:v for k,v in want.items() if k!="downloads"}); ok("data same",s.ask("GET","/v1/levels/"+id+"/data")[1]["data"]==data)
    ok("still signed in",s.ask("GET","/v1/me",None,mia)[1]["name"]=="MIA"); ok("password works",s.ask("POST","/v1/login",dict(name="BOSS",password="good pass 9x"))[1]["me"]["role"]=="owner"); ok("replaced, with a copy",s.ask("GET","/v1/users/TEMP")[0]==404 and glob.glob(s.dir+"/backups/before-import-*.zip")); ok("original untouched",before=={f:open(f,"rb").read() for f in glob.glob(c.dir+"/*/*")}); s.stop()
def hubpage():
    s=S("py",17116); web=17116+2000; s.p.stdin.write("showpanel\n"); s.p.stdin.flush(); 
    for _ in range(80):
        time.sleep(.1); link=re.findall(r"/enter\?(\S+)",open(s.dir+"/out.txt").read())
        if link: break
    link=link[-1]
    def q(m,p,b=None,**h):
        c=http.client.HTTPConnection("127.0.0.1",web,timeout=10); h={k.replace("_","-"):v for k,v in h.items()}; c.request(m,p,b,h); r=c.getresponse(); return r.status,r.read().decode(),r.getheader("Set-Cookie") or ""
    ok("locked",q("GET","/")[0]==403 and q("GET","/enter?"+link[:-1]+("1" if link[-1]=="0" else "0"))[0]==403 and q("GET","/enter?link.99999999999999.x.y")[0]==403); st,_,ck=q("GET","/enter?"+link); ok("in",st==200 and "HttpOnly" in ck and "SameSite=Strict" in ck); ck=ck.split(";")[0]
    ok("once",q("GET","/enter?"+link)[0]==403); ok("page",q("GET","/",Cookie=ck)[0]==200); H=dict(X_Hub="1",Content_Type="application/json"); B='{"do":"overview"}'
    ok("api",q("POST","/api",B,Cookie=ck,**H)[0]==200); ok("api needs cookie",q("POST","/api",B,**H)[0]==401 and q("POST","/api",B,Cookie="arrowythm_hub="+link,**H)[0]==401); ok("other sites",q("POST","/api",B,Cookie=ck,Content_Type="application/json")[0]==403 and q("POST","/api",B,Cookie=ck,Origin="http://evil.com",**H)[0]==403 and q("POST","/api",B,Cookie=ck,X_Hub="1",Content_Type="text/plain")[0]==403); ok("other name",q("GET","/",Cookie=ck,Host="evil.com:%d"%web)[0]==403)
    me=os.popen("hostname -I").read().split()[0]
    for p in (web,s.port,s.port+1000):
        try: socket.create_connection((me,p),1).close(); ok("only here %d"%p,False)
        except OSError: ok("only here",True)
    s.p.stdin.write("restart\n"); s.p.stdin.flush(); time.sleep(3.5); ok("still in after restart",q("POST","/api",B,Cookie=ck,**H)[0]==200)
    os.kill(s.p.pid,signal.SIGKILL); s.p.wait(); time.sleep(.7)
    try: q("GET","/"); ok("panel leaves with the server",False)
    except OSError: ok("panel leaves with the server",True)
if __name__=="__main__":
    parts=[broken,floods,people,versions,numbers,suggest,retitle,arrows,hitsleft,dual,points,songs,fromold,oldserver,hubpage]
    if len(sys.argv)>1: parts=[p for p in parts if p.__name__ in sys.argv]
    def go(p):
        try: p()
        except BaseException as e: import traceback; bad.append(p.__name__); traceback.print_exc()
    with ThreadPoolExecutor(15) as ex: list(ex.map(go,parts))
    print(good,"passed,",len(bad),"failed"); [k.kill() for k in KIDS]; os._exit(bool(bad))
