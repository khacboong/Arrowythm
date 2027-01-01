# The same visits to the C# server and to the Python one must get the same answers.
import re, random
from concurrent.futures import ThreadPoolExecutor
from client import *
SAME=dict(playerMb=20,limits=2)      # the Python server gives players more
VOLATILE={"token","id","made","changed","at","seed","secret","uri","code","startIn","seeking","waited"}
def norm(v,ids):
    if isinstance(v,dict): return {k:("*" if k in VOLATILE and not isinstance(x,(dict,list)) else norm(x,ids)) for k,x in v.items() if k not in ("version","file","songs","songMb","suggest","hits","hitsLeft","dual")}
    if isinstance(v,list): return ["*"]*len(v) if v and all(isinstance(x,str) and len(x)==10 for x in v) else [norm(x,ids) for x in v]
    if isinstance(v,str):
        for a,b in ids.items(): v=v.replace(a,b)
        return re.sub(r"WAIT \d+ SECONDS","WAIT N SECONDS",v)
    return v
def scenario(kind,port):
    s=S(kind,port,**SAME); log=[]; ids={}
    def do(label,m,p,b=None,t=None,f=None):
        st,o=s.ask(m,p,b,t,f); log.append((label,st,norm(o,ids))); return o
    P=lambda label,p,b=None,t=None,f=None:do(label,"POST",p,b if b is not None else {},t,f)
    G=lambda label,p,t=None,f=None:do(label,"GET",p,None,t,f)
    G("info","/v1/info")
    for n in ["ab","A B C","<SCRIPT>","../../ETC","...","ABCDEFGHIJKLMNOPQ","É́é́","A\0BC",None,5,"ıstanbul","straße"]: P("reg %r"%n,"/v1/register",dict(name=n,password="good pass 9x",terms=True))
    for w in ["short","password123","aaaaaaaaaa","PLAYER1X","x"*200+"abc",None,7]: P("weak %r"%w,"/v1/register",dict(name="PLAYER1X",password=w,terms=True))
    P("no terms","/v1/register",dict(name="NOTERM",password="good pass 9x"))
    P("bad owner code","/v1/register",dict(name="EVIL",password="good pass 9x",terms=True,ownerCode="nope"))
    own=P("owner","/v1/register",dict(name="boss",password="good pass 9x",terms=True,ownerCode=s.code()))["token"]
    T={n:P("reg "+n,"/v1/register",dict(name=n,password="good pass 9x",terms=True))["token"] for n in ("MIA","BOB","CAT")}; T["BOSS"]=own
    P("taken","/v1/register",dict(name="mia",password="good pass 9x",terms=True)); G("info2","/v1/info")
    one=s.fresh()
    for i in range(5): P("signup limit %d"%i,"/v1/register",dict(name="SPAM%d"%i,password="good pass 9x",terms=True),None,one)
    for t in (None,T["MIA"],"x"):
        for p in ("/v1/me","/v1/owner/settings","/v1/owner/players","/v1/nothing","/v1/levels/zzz","/v1/stars","/v1/users/MIA","/v1/users/nobody"): G("get "+p,p,t)
        P("own set","/v1/owner/settings",dict(name="PWNED"),t); P("own ban","/v1/owner/player",dict(name="BOSS",do="ban"),t); P("me","/v1/me",dict(status="hi <b> \u202e x\n!",look=9999,tint=-4,role="owner",verified=True),t)
    G("no2fa","/v1/owner/settings",own); P("2fa bad pw","/v1/2fa/start",dict(password="nope"),own); P("2fa early","/v1/2fa/confirm",dict(code="123456"),own); P("2fa off early","/v1/2fa/off",dict(password="x"),own)
    sec=P("2fa start","/v1/2fa/start",dict(password="good pass 9x"),own)["secret"]; P("2fa bad","/v1/2fa/confirm",dict(code="000000"),own)
    rec=P("2fa ok","/v1/2fa/confirm",dict(code=totp(sec,-1)),own)["recovery"]
    L=lambda label,n,p,c="",f=None:P(label,"/v1/login",dict(name=n,password=p,code=c),None,f)
    L("need code","BOSS","good pass 9x"); L("bad code","BOSS","good pass 9x","111111"); c=totp(sec); L("code","boss","good pass 9x",c); L("replay","BOSS","good pass 9x",c); L("recovery","BOSS","good pass 9x"," "+rec[0].lower()); L("recovery twice","BOSS","good pass 9x",rec[0])
    L("nobody","NOBODY","x"); L("wrong","MIA","x"); home=s.fresh(); L("home","MIA","good pass 9x","",home)
    for i in range(8): L("guess %d"%i,"MIA","guess")
    L("locked","MIA","good pass 9x"); L("home still","MIA","good pass 9x","",home)
    one=s.fresh()
    for i in range(12): L("many %d"%i,"Q%d"%i,"zz","",one)
    P("login types","/v1/login",dict(name=5.5,password=[],code=True)); P("login long","/v1/login",dict(name="X"*20,password="y"*200))
    O=lambda label,b:P("owner "+label,"/v1/owner/player",b,own)
    G("settings","/v1/owner/settings",own); P("set","/v1/owner/settings",dict(name="My Server!",message="hello ~ there",serverMb=2048.7,playerMb=-5,port=1),own); P("set bad","/v1/owner/settings",dict(name="<b>"),own); P("set back","/v1/owner/settings",dict(playerMb=20,signUps=False),own)
    P("closed","/v1/register",dict(name="LATE",password="good pass 9x",terms=True)); P("open","/v1/owner/settings",dict(signUps=True),own)
    O("limit",dict(name="cat",do="limit",mb=5)); O("limit usual",dict(name="CAT",do="limit",mb=-1)); O("what",dict(name="CAT",do="dance")); O("nobody",dict(name="ZED",do="ban")); O("self",dict(name="BOSS",do="ban")); O("verify",dict(name="BOB",do="verify")); O("mod",dict(name="BOB",do="moderator")); G("mod no 2fa","/v1/owner/players",T["BOB"])
    O("ban",dict(name="CAT",do="ban",hours=2,why="bad <b>")); G("banned token","/v1/me",T["CAT"]); L("banned login","CAT","good pass 9x"); O("forever",dict(name="CAT",do="ban",hours=1e9)); L("banned forever","CAT","good pass 9x"); O("unban",dict(name="CAT",do="unban")); T["CAT"]=L("back","CAT","good pass 9x")["token"]
    G("players","/v1/owner/players?q=a&page=0",own); G("players2","/v1/owner/players?page=xx",own)
    # levels
    pub=lambda label,who,name,data,**kw:P(label,"/v1/levels",dict(name=name,about="hi <b> there",data=data,**kw),T[who])
    bad=[("empty","{}"),("zzz","zzz"),("few",lv(5)),("bpm",lv(bpm=5000)),("nan",'{"v":1,"tune":"battle","bpm":1e999}'),("tune",lv(tune="../x")),("song",lv(tune="",song=-4)),("kind",lv(kinds=99,n=90)),("half",lv(notes=[1.5,0,0]*20)),("true",lv(notes=[True,0,0]*20)),("wall",lv(notes=[0,0,0]*40)),("long",lv(notes=[100000,0,0]*20)),("many",lv(4001)),("v3",lv(v=3)),("rate",lv(v=2,rate=300)),("back",lv(v=2,back=31)),("paces",lv(v=2,paces=[1,999])),("paces order",lv(v=2,paces=[3,80,2,80])),("dup",'{"v":1,"v":1}'),("deep","["*40),("off",lv(offset=61)),("speed",lv(speed=99))]
    for i,(n,x) in enumerate(bad): pub("bad "+n,["MIA","BOB","CAT","BOSS"][i%4],"BAD",x) if i<20 else None
    log.append(("x",0,0))
    s.stop(); s.start()                              # clears the upload limits
    o=pub("publish","MIA","First <Steps>",lv()); id=o["id"]; ids[id]="LEVEL"; A="/v1/levels/"+id
    pub("steal","BOB","MINE",lv(),id=id); pub("update","MIA","STEPS TWO",lv(30),id=id); pub("short name","MIA","A",lv()); pub("no id","MIA","ABC",lv(),id="nope")
    d=G("data",A+"/data")["data"]; G("card",A,own); G("missing",A+"/zzz"); G("deep path",A+"/data/x"); G("upper","/v1/levels/"+id.upper())
    o=pub("v2","MIA","STEPS TWO",lv(30,v=2,back=3,tint=2,light=1,ring=4),id=id); G("data2",A+"/data")
    o=pub("v2b","BOB","FAST ONE",lv(30,1234567,v=2,rate=150,paces=[0,80,1,70,6,120],bpm=133.7,offset=.25)); b2=o["id"]; ids[b2]="LEVEL2"; G("data v2b","/v1/levels/"+b2+"/data")
    X=lambda who,w,b=None,lvl=None:P(who+" "+w+" "+json.dumps(b),"/v1/levels/"+(lvl or id)+"/"+w,b or {},T.get(who))
    X("MIA","like",dict(v=1)); X("BOB","like",dict(v=999)); X("CAT","like",dict(v=-1)); X("CAT","like",dict(v=0)); X("CAT","like",dict(v="x")); X("none","like",dict(v=1))
    X("BOB","face",dict(face=5)); X("BOB","score",dict(percent=50)); time.sleep(.1)
    for w in ("BOB","CAT","BOSS"): X(w,"start"); X(w,"score",dict(percent=20 if w!="BOB" else 10,score=dict(BOB=500,CAT=900,BOSS=10**9)[w]))
    X("CAT","start"); X("CAT","score",dict(percent=5)); X("BOB","face",dict(face=6)); X("BOB","face",dict(face=5)); X("CAT","face",dict(face=1)); X("MIA","face",dict(face=1))
    X("CAT","start"); X("CAT","score",dict(percent=100,score=3)) ; time.sleep(1.2); 
    for w in ("CAT","BOB"): X(w,"start")
    time.sleep(1.5)
    X("CAT","score",dict(percent=100,score=700)); G("board",A+"/board",T["BOB"]); X("MIA","rate",dict(face=3)); X("BOSS","rate",dict(face=9)); X("BOSS","rate",dict(face=4)); G("stars","/v1/stars",T["CAT"])
    X("BOB","score",dict(percent=100,score=900)); time.sleep(2.1); G("stars2","/v1/stars",T["CAT"]); s.stop(); s.start(); pub("rated looks","MIA","STEPS 3",lv(30,v=2,back=5),id=id); pub("rated change","MIA","STEPS 3",lv(31),id=id); X("BOSS","rate",dict(face=-1)); time.sleep(2.1); G("stars3","/v1/stars"); G("profile","/v1/users/cat")
    pub("change","MIA","STEPS 3",lv(40),id=id); G("board empty",A+"/board",T["BOB"])
    X("BOB","comment",dict(text="cool \u202e<script>\n level!!")); X("BOB","comment",dict(text="second")); X("CAT","comment",dict(text="third")); X("CAT","comment",dict(text="~~")); 
    X("CAT","likecomment",dict(comment=1,on=True)); X("BOB","likecomment",dict(comment=1,on=True)); X("CAT","likecomment",dict(comment=77,on=True)); G("comments",A+"/comments",T["BOB"]); G("by likes",A+"/comments?sort=likes",T["MIA"]); G("page",A+"/comments?page=3")
    X("CAT","uncomment",dict(comment=1)); X("BOB","uncomment",dict(comment=1)); X("MIA","uncomment",dict(comment=2)); X("BOSS","uncomment",dict(comment=3))
    X("MIA","feature",dict(on=True)); X("BOSS","feature",dict(on=True)); X("BOSS","feature",dict(on=True),b2); time.sleep(.01)
    for q in ("tab=featured","tab=recent","tab=downloads","tab=likes","tab=zz&page=9","by=bob","q=steps","q="+id,"q=%00%zz","by=nobody","q=song"): G("shelf "+q.replace(id,"ID"),"/v1/levels?"+q)
    P("ping","/v1/ping",dict(level="L"+id),T["BOB"]); g=s.fresh()
    for i in range(9): P("guest","/v1/ping",dict(guest="g%d"%i),None,g)
    time.sleep(1.1); G("info crowd","/v1/info"); G("card playing",A)
    O("no room",dict(name="CAT",do="limit",mb=0)); pub("no room","CAT","CATS",lv()); P("uploads off","/v1/owner/settings",dict(uploads=False),own); pub("closed","MIA","NOPE",lv())
    # duels
    D=lambda who,w,b=None:P("duel "+who+" "+w,"/v1/duel/"+w,b or {},T.get(who))
    D("none","find"); D("MIA","find"); D("MIA","find"); D("BOB","find"); D("MIA","state",dict(ready=True)); D("BOB","state",dict(done=True,score=99,at=50)); D("BOB","state",dict(ready=True)); D("CAT","state"); time.sleep(5.6)
    D("MIA","state",dict(at=.3,hp=9999,done=True,combo=-4)); D("BOB","state",dict(at=.2,hp=80)); D("MIA","state",dict(at=.4)); D("BOB","state",dict(at=.45,dead=True)); D("MIA","state",dict(at=.6,hp=50)); D("BOB","state"); D("BOB","leave"); D("BOB","state"); D("MIA","leave")
    code=D("CAT","host")["code"]; D("CAT","join",dict(code=code)); D("BOB","join",dict(code="AAAAAA")); D("BOB","join",dict(code=code.lower())); D("CAT","leave"); D("BOB","state"); D("BOB","leave"); D("CAT","host",dict(level=b2)); D("CAT","host",dict(level="x")); D("CAT","host",dict(level=id)); D("CAT","leave"); D("CAT","dance")
    # accounts again
    P("pw weak","/v1/password",dict(password="good pass 9x",next="short"),T["BOB"]); T["BOB"]=P("pw","/v1/password",dict(password="good pass 9x",next="new good 77"),T["BOB"])["token"]
    P("logout","/v1/logout",{},T["CAT"]); G("after logout","/v1/me",T["CAT"]); T["CAT"]=L("cat","CAT","good pass 9x")["token"]; P("logout all","/v1/logout-all",{},T["CAT"]); T["CAT"]=L("cat","CAT","good pass 9x")["token"]
    X("CAT","delete"); X("BOSS","delete",{},b2); G("gone","/v1/levels/"+b2); P("del wrong","/v1/delete-account",dict(password="x"),T["MIA"]); P("del","/v1/delete-account",dict(password="good pass 9x"),T["MIA"]); G("level gone",A); P("del owner","/v1/delete-account",dict(password="good pass 9x"),own); G("info end","/v1/info")
    time.sleep(1.5); s.stop(); return s.dir,log
if __name__=="__main__":
    with ThreadPoolExecutor(2) as ex: (cd,c),(pd,p)=ex.map(lambda a:scenario(*a),[("cs",17011),("py",17012)])
    bad=0
    for a,b in zip(c,p):
        if a!=b: bad+=1; print("DIFF",a[0],"\n   C#",a[1:],"\n   PY",b[1:]) if bad<16 else None
    print(len(c),len(p),"steps,",bad,"differ"); print(cd,pd); sys.exit(bad>0)
