"""Runs the Stats self-test in the game through Celestine Client's own play job, with the player's files put back after.

    ./deploy.sh      first: a Debug build, since a Release build has no self-test
    python3 tools/selftest.py <Celestine Client checkout> <game folder> <output folder> <mode>

Modes: pictures, speed, work, editor, rest; levels and hard (judgement counts) take long. See Stats/Dev/SelfTest.cs."""
import json,subprocess,sys,time,threading,queue,os,glob,shutil,filecmp
W,G,OUT,WHAT=sys.argv[1:5]; KEEP=OUT+'-before'
if subprocess.run(['pgrep','-f',r'target/(debug|release)/cp-']).returncode==0: sys.exit('the Rust game is open: not now')
if subprocess.run(['pgrep','-x','ADanceOfFireAndIce']).returncode==0: sys.exit('a game is already running: not touching it')
armed=[p for m in ('Topaz','Sapphire','CamDisplay') for p in glob.glob(f'{G}/Mods/{m}/selftest')]+glob.glob(f'{G}/Mods/Quartz/**/*selftest*arm*',recursive=True)
if armed: sys.exit('another self-test is armed: '+', '.join(armed))
shutil.rmtree(OUT,ignore_errors=True); shutil.rmtree(KEEP,ignore_errors=True); os.makedirs(OUT)
places=[p for p in ('User','UserData','Mods/Topaz','Mods/Sapphire','Mods/Quartz/UserData') if os.path.isdir(f'{G}/{p}')]
for p in places: shutil.copytree(f'{G}/{p}',f'{KEEP}/{p}')
had=os.path.isdir(G+'/PrismStats'); os.makedirs(G+'/PrismStats',exist_ok=True)
# The test presses F and J; Topaz's key limiter would drop them. The copy in KEEP puts the player's setting back.
limiter=G+'/Mods/Topaz/Settings.xml'
if os.path.exists(limiter):
    xml=open(limiter,encoding='utf-8').read(); off=xml.replace('<KeyLimiterEnabled>true<','<KeyLimiterEnabled>false<')
    if off!=xml: open(limiter,'w',encoding='utf-8').write(off)
open(G+'/PrismStats/selftest','w').write(OUT+'|'+WHAT)
main=glob.glob(W+'/cli/bin/*.dart')[0]
b=subprocess.Popen(['dart','run',main,'backend'],cwd=W+'/cli',stdin=subprocess.PIPE,stdout=subprocess.PIPE,text=True,bufsize=1)
q=queue.Queue(); threading.Thread(target=lambda:[q.put(l) for l in b.stdout],daemon=True).start(); n=0
def ask(op,args={},job=False,limit=60):
    global n; n+=1
    b.stdin.write(json.dumps({'v':1,'id':n,'op':op,'args':args})+'\n'); b.stdin.flush(); end=time.time()+limit
    while time.time()<end:
        try: m=json.loads(q.get(timeout=1))
        except queue.Empty: continue
        if not job and m.get('id')==n: return m
        if job and 'code' in m or m.get('ok') is False: return m
    return {'timeout':op}
running=lambda: subprocess.run(['pgrep','-x','ADanceOfFireAndIce'],stdout=subprocess.DEVNULL).returncode==0
try:
    q.get(timeout=60); time.sleep(4)
    print('play',ask('play',{'steam':True},job=True)); t=time.time()
    while not running() and time.time()-t<60: time.sleep(1)
    print('running' if running() else 'did not start'); log=OUT+'/selftest.log'
    # Started from a script, the game opens behind other windows and drops its keyboard hook's keys there: the hard mode
    # waits 20 s at the menu for a click on the game's window, and its check of those keys fails without one.
    quiet=time.time(); size=-1
    while running() and time.time()-quiet<30:
        now=sum(os.path.getsize(f) for f in glob.glob(OUT+'/**',recursive=True))
        if now!=size: size=now; quiet=time.time()
        time.sleep(1)
    if running(): print('nothing new for 30 s: quitting it',ask('quitGame',{},job=True,limit=45)); time.sleep(5)
    print('lived',round(time.time()-t),'s')
    print(''.join(l for l in open(log) if l.split(' ')[0] in('PASS','FAIL','SELFTEST','page','scene','missing')) if os.path.exists(log) else 'NO LOG')
    r=OUT+'/record/stats.json'
    if WHAT=='rest': m=json.load(open(r))['Main'] if os.path.exists(r) else {}; print('on disk after quitting in a level:',{k:m.get(k) for k in('Attempts','Seconds','Deaths')},len(m.get('Maps',{})),'map')
finally:
    b.stdin.close()
    if not running():
        for p in places:
            for d,_,fs in os.walk(f'{KEEP}/{p}'):
                for f in fs:
                    old=os.path.join(d,f); now=G+old[len(KEEP):]
                    # Another session's own test files are not the player's.
                    if f.endswith(('.dll','Log.txt')) or f.startswith('selftest'): continue
                    if not os.path.exists(now) or not filecmp.cmp(old,now,shallow=False): shutil.copy2(old,now); print('put back',now[len(G)+1:])
        left=os.listdir(G+'/PrismStats'); print('PrismStats:',left)
        if not had and not left: os.rmdir(G+'/PrismStats')
