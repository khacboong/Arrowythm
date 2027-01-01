import random; from client import *
s=S("py",17200,**{"name":"Arrowythm Official Server"}); own=s.reg("BOSS",s.code())[1]["token"]; R=random.Random(4)
N="MIA BOB CATNIP NOVA.X ZEPHYR PIXEL-9 LUMEN RIFT ORBIT-7 KESTREL MOTH TAPIOCA GLITCH.EXE WREN ECHO QUARTZ SOL HAZEL JUNO MARBLE FROST ONYX TOFFEE".split(); T={n:s.reg(n)[1]["token"] for n in N}
ids=[]
for n,name in zip(N,"EMBER RUSH,NIGHT TRAIN,SPIRAL GARDEN,COLD HANDS,LAST LIGHT,GHOST NOTES,PAPER MOON,OVERDRIVE,SLOW BURN,GLASS CITY,TWIN FLAMES,HOLLOW".split(",")):
    k=R.randrange(60,400); st=[x for i in range(k) for x in (R.choice([12,24,24,48]) if i else 0,R.randrange(20),R.randrange(8))]
    ids.append(s.ask("POST","/v1/levels",dict(name=name,about="A SHORT TRIP THROUGH THE DARK",suggest=R.randrange(6),data=lv(notes=st,**(dict(tune="",song=R.randrange(9**7),name="NEON HARBOR",by="KAIRO") if R.random()<.5 else {}))),T[n])[1]["id"])
for n,num,ty,why,b,ti,k in (("MIA","a.mp3","mp3","artist","KAIRO, BY MESSAGE ON NEWGROUNDS","NEON HARBOR",5),("BOB","a.ogg","ogg","licence","CC BY 4.0","STILL WATER",1),("CATNIP","low.mp3","mp3","own","","PAPER BOATS",0),("ECHO","a.wav","wav","own","","FIRST DEMO",0)):
    d=open(ROOT+"/tests/audio/"+num,"rb").read(); h=hashlib.sha256(d).hexdigest()
    s.ask("POST","/v1/songs",dict(sha=h,bytes=len(d),type=ty,**(dict(rights=why,note=b) if b else {}),title=ti,artist="KAIRO" if b else n,song=702841 if k==5 else 0),T[n]); c=http.client.HTTPConnection("127.0.0.1",s.port); c.request("POST","/v1/songs/data",d,{"X-Forwarded-For":s.fresh(),"Authorization":"Bearer "+T[n]}); c.getresponse().read()
    for m in N[5:5+k]: o=json.loads(lv(80)); o.update(v=2,tune="",song=0,sha=h); s.ask("POST","/v1/levels",dict(name="SONG BY "+m.split(".")[0],suggest=4,data=json.dumps(o)),T[m])
for i in ids:
    for n in N:
        if R.random()<.5: s.ask("POST","/v1/levels/"+i+"/like",dict(v=R.choice([1,1,1,-1])),T[n])
        if R.random()<.7: s.ask("GET","/v1/levels/"+i+"/data",None,T[n])
        if R.random()<.2: s.ask("POST","/v1/levels/"+i+"/start",{},T[n]); s.ask("POST","/v1/levels/"+i+"/score",dict(percent=0,score=R.randrange(3000),hitsLeft=0),T[n]); s.ask("POST","/v1/levels/"+i+"/face",dict(face=R.randrange(6)),T[n])
        if R.random()<.15: s.ask("POST","/v1/levels/"+i+"/comment",dict(text=R.choice(["THIS ONE IS SO GOOD","THE DROP AT THE END!","TOO HARD FOR ME","WHO ELSE GOT 98%?","NEEDS MORE SLIDERS"])),T[n])
s.hub("act_level",id=ids[0],act="feature"); s.hub("act_level",id=ids[1],act="rate",face=4); s.hub("act_level",id=ids[3],act="hide"); s.hub("act_level",id=ids[11],act="delete")
A=lambda n,a,**k:s.hub("act_player",name=n,act=a,**k); A("MIA","verify"); A("NOVA.X","moderator"); A("RIFT","ban",hours=72,why="spam"); A("MOTH","mute",hours=24); s.hub("block",address="203.0.113.77",hours=168,why="password guessing"); s.hub("set",values=dict(words=["spoiler","badword"])); s.hub("backup")
for i in range(3): s.ask("POST","/v1/login",dict(name="BOSS",password="x"),f="198.51.100.4")
# older dates, so the charts have something to show
time.sleep(1.5); s.stop(); import glob
for f in glob.glob(s.dir+"/accounts/*.json")+glob.glob(s.dir+"/levels/*.json"):
    o=json.load(open(f)); o["made"]-=int(R.random()**1.4*13*864e5); [b.update(percent=R.choice([100,100,R.randrange(5,99)]),hitsLeft=R.randrange(-1,6)) for b in o.get("best",{}).values()]; json.dump(o,open(f,"w"))
s.start(); print(s.dir,flush=True); s.p.stdin.write("showpanel\n"); s.p.stdin.flush()
end=time.time()+900
while time.time()<end:
    for n in R.sample(N,R.randrange(6,14)): s.ask("POST","/v1/ping",dict(level=R.choice(["","L"+R.choice(ids[:11]).upper()])),T[n])
    for n in N[:3]: s.ask("POST","/v1/duel/find",{},T[n]); s.ask("POST","/v1/duel/state",dict(ready=True,at=3,hp=80,score=5200),T[n])
    time.sleep(3)
