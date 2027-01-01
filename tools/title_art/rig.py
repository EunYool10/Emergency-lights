import cv2,numpy as np
from scipy import ndimage as ni
src=cv2.imread('source.png').astype(np.float32)/255
H,W=src.shape[:2]
ch=np.load('dbg/ch.npy');hair=np.load('dbg/hair.npy');PAD=56
ss=lambda a,b,x:(lambda t:t*t*(3-2*t))(np.clip((x-a)/(b-a),0,1))
yy,xx=np.mgrid[0:H+PAD,960:W+PAD].astype(np.float32)
h=np.pad(hair[:,960:],((0,PAD),(0,PAD)),mode='reflect')
knots=[960,1200,1290,1340,1500,1560,1600,1800]
ya=np.interp(xx,knots,[420,420,430,470,470,360,290,290]);yb=np.interp(xx,knots,[720,720,690,575,560,450,425,425])
head=1-ss(0,1,(yy-ya)/(yb-ya))
hm=ni.gaussian_filter((h>.5).astype(np.float32),9); hm=np.clip(hm*1.6,0,1)
side=ss(400,640,yy)*(1-ss(1290,1350,xx))*hm
back=ss(230,520,yy)*ss(1530,1590,xx)*np.clip(ni.gaussian_filter((h>.5).astype(np.float32),14)*1.4,0,1)
breath=ss(500,680,yy)
lock=ss(360,560,yy)*(1-ss(640,690,yy))*ss(1470,1490,xx)*(1-ss(1535,1555,xx))*ni.gaussian_filter((h>.5).astype(np.float32),5)
bang=ss(235,370,yy)*(1-ss(380,420,yy))*ss(1190,1230,xx)*(1-ss(1500,1540,xx))*ni.gaussian_filter((h>.5).astype(np.float32),5)
bp=np.array([(x/1.9,y/1.9) for x,y in [(290,1900),(292,1660),(315,1585),(365,1510),(430,1440),(530,1370),(650,1300),(760,1180),(930,1060),(1100,1000),(1260,1090),(1300,1200),(1318,1320),(1310,1900)]]).round().astype(np.int32)
bm=np.zeros(h.shape,np.uint8);cv2.fillPoly(bm,[bp],255);bm=ni.gaussian_filter(bm.astype(np.float32)/255,6)
side*=1-bm;back*=1-bm;lock*=1-ss(590,630,yy)
def poly4(p):
    m=np.zeros(((H+PAD)*4,(W+PAD-960)*4),np.uint8)
    q=np.array([((1230+x/4-960)*4,(270+y/4)*4) for x,y in p]).round().astype(np.int32)
    cv2.fillPoly(m,[q],255);return cv2.resize(m,(W+PAD-960,H+PAD),interpolation=cv2.INTER_AREA).astype(np.float32)/255
openL=poly4([(215,500),(240,465),(290,430),(380,420),(430,450),(445,490),(440,525),(385,555),(330,580),(270,570),(230,540)])
openR=poly4([(700,290),(740,240),(780,205),(860,185),(940,180),(985,185),(985,250),(960,300),(900,335),(820,350),(760,340)])
gaze=np.clip(ni.gaussian_filter(openL+openR,2.2)*1.25-.12,0,1)
def w(n,*c):
    a=np.dstack([c[2],c[1],c[0]]+([c[3]] if len(c)>3 else [])); a=cv2.resize(a.astype(np.float32),None,fx=.5,fy=.5,interpolation=cv2.INTER_AREA)
    cv2.imwrite('out/'+n,(np.clip(a,0,1)*255+.5).astype(np.uint8))
w('guard_weights_a.png',head,side,back); w('guard_weights_b.png',bang,lock,breath)
g=np.clip(gaze,0,1)
# ---- eyelids, built at 4x in the eye patch ----
PX,PY,PW,PH=1230,270,300,160; S=4
big=cv2.resize(src[PY:PY+PH,PX:PX+PW],None,fx=S,fy=S,interpolation=cv2.INTER_CUBIC)
Y,X=np.mgrid[0:PH*S,0:PW*S].astype(np.float32)
bL=big.max(2); pur=(big[...,0]+big[...,2])/2-big[...,1]
eyes=[ # upper lash centre line, lower lid line, lid colour sample
 dict(x=[150,190,240,300,370,440,470],u=[522,490,440,408,405,440,478],l=[530,548,570,582,568,530,492],th=34,skin=(570,620)),
 dict(x=[650,700,760,830,900,970,1015],u=[300,235,190,165,152,168,222],l=[312,335,352,354,338,300,242],th=34,skin=(570,620))]
frames=[]
for c in (.55,1.0):
    img=big.copy();A=np.zeros(bL.shape,np.float32)
    for e in eyes:
        from scipy.interpolate import PchipInterpolator as P
        u=P(e['x'],e['u'],extrapolate=True)(X);l=P(e['x'],e['l'],extrapolate=True)(X)
        xr=ss(e['x'][0]-6,e['x'][0]+26,X)*(1-ss(e['x'][-1]-26,e['x'][-1]+6,X))
        nu=u+(l-u)*c*.93                                   # moved lash line
        sx,sy=e['skin'];sk=ni.gaussian_filter(big,(14,14,0))[sy,sx]
        t=np.clip((Y-u)/np.maximum(nu-u,1),0,1)
        lid=sk*(.76+.17*t)[...,None]*np.array([.96,.93,1.04])
        cover=ss(-20,-4,Y-u)*(1-ss(-3,3,Y-nu))*xr
        keep=ss(.10,.16,pur)*(Y<u+26)*0                       # strands are redrawn below
        out=img*(1-cover[...,None])+lid*cover[...,None]
        # carry the painted lash band down to the new line, thinner when shut
        k=1.0+.75*c
        my=(u+(Y-nu)*k).astype(np.float32)
        las=cv2.remap(big,X,my,cv2.INTER_LINEAR)
        lm=(1-ss(.26,.42,las.max(2)))*(1-ss(e['th']*.55,e['th']*.8,np.abs(my-u)))*xr
        lm=ni.gaussian_filter(lm,1.5)
        out=out*(1-lm[...,None])+las*lm[...,None]
        a=np.clip(np.maximum(cover,lm)*1.2,0,1)
        # hide the original lower lashes/white left under the lid when shut
        img=out;A=np.maximum(A,ni.gaussian_filter((a>.02).astype(np.float32),3))
    small=cv2.resize(img,(PW,PH),interpolation=cv2.INTER_AREA);as_=cv2.resize(A,(PW,PH),interpolation=cv2.INTER_AREA)
    frames.append(np.dstack([small,as_]))
cv2.imwrite('out/guard_eyelids.png',(np.clip(np.vstack(frames),0,1)*255+.5).astype(np.uint8))
# gaze mask goes in its own full-res patch over the eyes
gp=g[PY:PY+PH,PX-960:PX-960+PW];cv2.imwrite('out/guard_gaze.png',(gp*255).astype(np.uint8))
v=[big[...,:3]]+[cv2.resize(f[...,:3]*f[...,3:]+src[PY:PY+PH,PX:PX+PW]*(1-f[...,3:]),None,fx=4,fy=4,interpolation=cv2.INTER_CUBIC) for f in frames]
v.append(np.dstack([cv2.resize(gp,None,fx=4,fy=4)]*3)*.5+big*.5)
cv2.imwrite('dbg/eyes.png',(np.clip(np.vstack([np.hstack(v[:2]),np.hstack(v[2:])]),0,1)*255).astype(np.uint8))
wv=cv2.imread('out/guard_weights_a.png');wb=cv2.imread('out/guard_weights_b.png');base=cv2.resize((ch[...,:3]*255).astype(np.uint8),(wv.shape[1],wv.shape[0]))
cv2.imwrite('dbg/weights.png',np.hstack([cv2.addWeighted(wv,.6,base,.8,0),cv2.addWeighted(wb,.6,base,.8,0)]))
