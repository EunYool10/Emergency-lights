import os;os.makedirs('audio',exist_ok=True)
import numpy as np,wave
from scipy import signal as sg
R=44100;rng=np.random.default_rng(11)
def wr(n,x,peak):
    x=x/np.abs(x).max()*peak
    with wave.open('audio/'+n+'.wav','wb') as w:w.setnchannels(1);w.setsampwidth(2);w.setframerate(R);w.writeframes((x*32767).astype('<i2').tobytes())
def bp(x,a,b):return sg.sosfilt(sg.butter(2,[a,b],'bandpass',fs=R,output='sos'),x)
def loop(x,f):  # crossfade the tail into the head
    k=int(f*R);t=np.linspace(0,1,k);y=x[:-k].copy();y[:k]=x[:k]*np.sqrt(t)+x[-k:]*np.sqrt(1-t);return y
T=lambda d:np.arange(int(d*R))/R
env=lambda d,a,r:np.minimum(1,T(d)/a)*np.minimum(1,(d-T(d))/r)
t=T(13);n=rng.normal(size=t.size)
wr('room_hum',loop(sum(a*np.sin(2*np.pi*f*t+p) for f,a,p in[(60,1,0),(120,.55,1),(180,.2,2),(240,.12,.5)])*(1+.08*np.sin(2*np.pi*t/4))+bp(n,70,380)*3,1),.5)
t=T(9);n=rng.normal(size=t.size)
wr('cctv_hiss',loop(bp(n,2500,8500)+.25*np.sin(2*np.pi*7800*t)*.3+bp(n,300,900)*.3,1),.4)
d=.42;n=rng.normal(size=T(d).size);gate=(np.repeat(rng.random(40),int(d*R/40)+1)[:n.size]>.35)
wr('vhs_glitch',(bp(n,700,6000)*gate+.35*sg.sawtooth(2*np.pi*(90+60*np.repeat(rng.random(12),n.size//12+1)[:n.size])*T(d)))*env(d,.004,.16),.5)
d=.3;n=rng.normal(size=T(d).size);wr('cctv_static',bp(n,1200,9000)*env(d,.01,.14),.45)
d=3.4;t=T(d);wr('shadow_drone',(np.sin(2*np.pi*(41*t-1.2*t*t))+.6*np.sin(2*np.pi*61.5*t+.8*np.sin(2*np.pi*.7*t))+bp(rng.normal(size=t.size),35,110)*2)*env(d,1.0,1.6),.6)
d=1.8;t=T(d);n=rng.normal(size=t.size);wr('shadow_drag',bp(n,220,1100)*(.25+np.clip(np.sin(2*np.pi*1.7*t),0,1)**2+.15*rng.random())*env(d,.3,.6),.4)
d=.05;t=T(d);wr('menu_move',np.sin(2*np.pi*1250*t)*np.exp(-t*110)+.3*rng.normal(size=t.size)*np.exp(-t*400),.3)
d=.16;t=T(d);wr('menu_select',np.sin(2*np.pi*620*t)*np.exp(-t*45)+.6*rng.normal(size=t.size)*np.exp(-t*220)+.5*np.sin(2*np.pi*170*t)*np.exp(-t*30),.45)
