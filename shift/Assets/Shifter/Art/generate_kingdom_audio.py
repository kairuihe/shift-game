import math,random,struct,wave,json
from pathlib import Path
out=Path('work/Shifter/Resources/KingdomAudio')
rate=22050
random.seed(31018)
def write(name,data):
 peak=max(.05,max(abs(x) for x in data))
 with wave.open(str(out/(name+'.wav')),'wb') as f:
  f.setnchannels(1);f.setsampwidth(2);f.setframerate(rate);f.writeframes(struct.pack('<'+'h'*len(data),*(int(max(-1,min(1,x/peak))*27000) for x in data)))
def note(buf,start,duration,midi,amp,timbre='bell'):
 freq=440*2**((midi-69)/12);a=int(start*rate);n=min(int(duration*rate),len(buf)-a)
 for j in range(n):
  t=j/rate;u=j/max(1,n)
  env=min(1,t/.015)*max(0,1-u)**(2 if timbre=='bell' else .6)
  sound=math.sin(2*math.pi*freq*t)+.23*math.sin(2*math.pi*freq*2.01*t)*math.exp(-t*4)
  if timbre=='brass':sound+=.3*math.sin(2*math.pi*freq*3*t)+.16*math.sin(2*math.pi*freq*5*t)
  buf[a+j]+=amp*sound*env
# Original motifs, each 8 bars at a deliberately different pace and harmonic register.
tracks={
 'Exploration':(80,[50,57,62,65,64,57,60,62],[38,41,36,43],'bell'),
 'Combat':(112,[50,50,57,53,55,50,58,57],[38,38,34,36],'brass'),
 'Tension':(72,[50,51,57,56,50,53,51,49],[38,39,37,34],'bell'),
 'Story':(64,[62,65,69,67,65,62,60,62],[38,41,45,43],'bell'),
 'Boss':(120,[38,45,50,51,48,45,44,38],[26,27,34,29],'brass')}
for name,(bpm,melody,bass,kind) in tracks.items():
 beat=60/bpm;duration=beat*32;data=[0.0]*int(duration*rate)
 for bar in range(8):
  root=bass[bar%4];note(data,bar*4*beat,beat*3.8,root,.17,'brass' if name in ('Boss','Combat') else 'bell')
  for slot in range(4):
   pos=bar*4*beat+slot*beat
   note(data,pos,beat*(.7 if name in ('Boss','Combat') else 1.4),melody[(bar*2+slot)%8],.10,kind)
   if name in ('Combat','Boss'):
    for j in range(int(.11*rate)):
     idx=int(pos*rate)+j
     if idx>=len(data):break
     t=j/rate;env=math.exp(-t*33);data[idx]+=.1*env*(math.sin(2*math.pi*(65-180*t)*t)+random.uniform(-.25,.25))
   if name=='Tension':note(data,pos+beat*.5,beat*.2,melody[(bar+slot)%8]+12,.045)
 # Seamless low background, musical events fade before boundary.
 for i in range(len(data)):
  t=i/rate;data[i]+=.018*math.sin(2*math.pi*55*t)*math.sin(math.pi*i/len(data))**2
 for i in range(len(data)):
  data[i]*=min(1,i/(rate*.008),(len(data)-1-i)/(rate*.008))
 write('Music_'+name,data)
# Environment texture uses distinct physical sound families, not the combat score.
for chapter,name in enumerate(['Workshop','Waterway','Archive','Garden','Palace','Core']):
 duration=16;n=int(rate*duration);data=[];low=0;high=0
 for i in range(n):
  t=i/rate;noise=random.uniform(-1,1);low=.99*low+.01*noise;high=.85*high+.15*noise
  if chapter==0:
   pulse=max(0,math.cos(2*math.pi*t*.5))**24
   val=.1*math.sin(2*math.pi*55*t)+.03*math.sin(2*math.pi*110*t)+.32*pulse*high+.025*math.sin(2*math.pi*440*t)*pulse
  elif chapter==1:
   val=.42*high*(.7+.3*math.sin(2*math.pi*t*.25))+.15*low+.025*math.sin(2*math.pi*(760*t+8*math.sin(t*2)))
  elif chapter==2:
   paper=max(0,math.sin(2*math.pi*t*.25))**18
   val=.4*low+.12*paper*noise+.012*math.sin(2*math.pi*660*t)*math.sin(2*math.pi*t*.0625)**2
  elif chapter==3:
   wind=.5+.5*math.sin(2*math.pi*t*.125)
   val=.65*low*wind+.05*noise*max(0,math.sin(2*math.pi*t*.5))**10+.018*math.sin(2*math.pi*120*t)
  elif chapter==4:
   val=.09*math.sin(2*math.pi*41.25*t)+.045*math.sin(2*math.pi*82.5*t)+.35*low+.035*high*max(0,math.cos(2*math.pi*t*.5))**20
  else:
   val=.1*math.sin(2*math.pi*55*t)*(1+.3*math.sin(2*math.pi*t*2))+.07*math.sin(2*math.pi*82.5*t)+.25*high*max(0,math.sin(2*math.pi*t*.25))**12
  # Small wrap fade avoids a discontinuity without perceptible gaps.
  edge=min(1,i/(rate*.05),(n-i)/(rate*.05));data.append(val*edge)
 write('Ambience_'+name,data)
config={'musicPaths':['KingdomAudio/Music_'+n for n in tracks], 'ambiencePaths':['KingdomAudio/Ambience_'+n for n in ['Workshop','Waterway','Archive','Garden','Palace','Core']], 'musicGain':.6,'ambienceGain':.13,'effectsGain':.8,'loopGain':.16,'crossfadeSeconds':2.4,'combatExitDelay':6.0,'minimumMusicStateSeconds':2.5,'maxVoices':28,'maxLoops':8}
(out/'audio-map.json').write_text(json.dumps(config,indent=2)+'\n')
print('Generated',len(tracks),'original music loops and 6 chapter environments.')
