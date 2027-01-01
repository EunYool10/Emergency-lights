import os;os.makedirs('out',exist_ok=True);os.makedirs('dbg',exist_ok=True)
import cv2,numpy as np
from scipy import ndimage as ni
src=cv2.imread('source.png').astype(np.float32)/255
H,W=src.shape[:2]
rng=np.random.default_rng(7)
def save(n,a): cv2.imwrite('out/'+n,(np.clip(a,0,1)*255+.5).astype(np.uint8))
def inpaint(img,mask,r=5):
    return cv2.inpaint((np.clip(img,0,1)*255).astype(np.uint8),mask.astype(np.uint8)*255,r,cv2.INPAINT_TELEA).astype(np.float32)/255
def grain(img,mask,s=.008):
    g=ni.gaussian_filter(rng.normal(size=(H,W)),.7);g=g/g.std()*s
    return np.where(mask[...,None],np.clip(img+g[...,None],0,1),img)
lin=lambda c:np.where(c<=.04045,c/12.92,((c+.055)/1.055)**2.4)
enc=lambda c:np.where(c<=.0031308,c*12.92,1.055*np.maximum(c,1e-9)**(1/2.4)-.055)
def matte(I,B,lo=.004,hi=.012):
    I,B=lin(np.clip(I,0,1)),lin(np.clip(B,0,1))
    # brighter-than-background matte that recomposes to the source
    d=(I-B)/np.maximum(1-B,1e-3); a=np.clip(d.max(2),0,1)
    a=np.where(a<lo,0,np.where(a<hi,a*(a-lo)/(hi-lo),a))
    F=np.clip((I-B*(1-a[...,None]))/np.maximum(a[...,None],1e-3),0,1)
    return np.dstack([enc(F),a])
L=src.max(2)
def box(x0,y0,x1,y1):
    m=np.zeros((H,W),bool);m[y0:y1,x0:x1]=1;return m
bg=src.copy()
# ---- character matte ----
br=lambda pts:(np.array([(960+x/1.9,y/1.9) for x,y in pts])*16).astype(np.int32)
outer=br([(281,610),(300,560),(345,500),(415,437),(408,300),(420,258),(590,106),(700,90),(830,79),(950,92),(1050,122),(1172,187),(1218,290),(1238,410),(1285,520),(1325,640),(1360,725),(1360,1800),(60,1800),(68,1740),(85,1680),(120,1625),(180,1570),(245,1515),(255,1465),(300,1390),(400,1302),(450,1268),(428,1250),(432,1180),(460,1080),(470,985),(440,975),(400,910),(382,800),(382,700),(408,612),(340,632),(290,628)])
core=br([(300,600),(430,445),(422,300),(435,270),(595,122),(830,96),(1040,135),(1160,200),(1205,300),(1225,410),(1270,530),(1310,650),(1360,760),(1360,1800),(303,1800),(299,1660),(322,1588),(371,1513),(433,1444),(534,1375),(643,1309),(650,1240),(600,1060),(540,960),(475,800),(450,600)])
def poly(p):
    m=np.zeros((H,W),np.uint8);cv2.fillPoly(m,[p],255,cv2.LINE_AA,4);return m.astype(np.float32)/255
po,pc=poly(outer),poly(core)
b,g,r=[ni.gaussian_filter(src[...,i],.6) for i in range(3)]
purple=(b+r)/2-g
hair=np.clip((purple-.030)/.035,0,1)
yy,xx=np.mgrid[0:H,0:W].astype(np.float32)
lefthair=(xx<1300)&(yy>325)
a=np.where(lefthair,np.maximum(hair*po,pc),po)
r0,r1=a[902:905].mean(0),a[927:930].mean(0)
for y in range(905,927):
    t=(y-905)/21;a[y,:1135]=(r0*(1-t)+r1*t)[:1135]
ca=a.copy()
# ---- plates for text ----
def lift(reg,thr,dil,name=None,r=5,lo=.004,hi=.012):
    global bg
    med=ni.median_filter(L,size=1)
    m=reg&(med>thr); 
    if name=='title.png':
        m=m|(box(44,296,116,348)&(med>.2))
        lb,n=ni.label(m);z=ni.sum(m,lb,range(1,n+1))
        for i,c in enumerate(ni.center_of_mass(m,lb,range(1,n+1))):
            if z[i]<260 and 260<c[1]<480 and c[0]<300: m[lb==i+1]=0
    m=ni.binary_dilation(m,iterations=dil)&reg
    B=inpaint(bg,m,r);B=np.where(m[...,None],ni.gaussian_filter(B,(2.5,2.5,0)),B);B=grain(B,m,.005)
    bx=np.argwhere(reg);y0,x0=bx.min(0);y1,x1=bx.max(0)+1
    mt=matte(src,B,lo,hi); mt[...,3]*=ni.gaussian_filter(m.astype(np.float32),1)*reg
    if name: save(name,mt[y0:y1,x0:x1])
    bg=np.where(m[...,None],B,bg); return m
lift(box(20,22,400,95),.30,4,None)                      # top-left stamp -> live text
lift(box(1540,20,1612,62),.3,4,'rec_text.png')
m=(src[...,2]>.35)&(src[...,1]<.3)&box(1608,22,1650,62); m=ni.binary_dilation(m,iterations=4)
bg=np.where(m[...,None],grain(inpaint(bg,m),m,.006),bg)
t=box(44,160,705,374)
lift(t,.56,5,'title.png',7)
lift(box(44,374,760,394),.24,3,'title_line.png')
lift(box(170,396,620,446),.36,4,'subtitle.png')
# selected frame + labels
rows=[(530,'new'),(595,'continue'),(655,'credits'),(716,'settings'),(776,'quit')]
fr=box(114,487,450,573)
y0,y1=480,580
lab=box(160,508,320,552)
m=ni.binary_dilation(lab&(L>.5),iterations=4)
noLab=np.where(m[...,None],inpaint(src,m,5),src)
k=((yy-y0)/(y1-y0))[...,None]
B=src[y0-4:y0].mean(0)[None]*(1-k)+src[y1:y1+4].mean(0)[None]*k
B=ni.gaussian_filter(B,(0,5,0));B=grain(np.where(fr[...,None],B,src),fr,.004).astype(np.float32)
f=matte(noLab,B,.0,.001);save('menu_frame.png',f[487:573,114:450])
def label(I,Bk,reg,n,thr):
    d=np.clip((I-Bk).max(2),0,1)*reg; d/=np.percentile(d[d>thr],85); d=np.clip((d-.08)/.92,0,1)
    bx=np.argwhere(reg);a0,b0=bx.min(0);a1,b1=bx.max(0)+1
    save(n,np.dstack([np.ones((H,W,3),np.float32),d])[a0:a1,b0:b1])
label(src,noLab,box(210,508,360,552),'label_new.png',.2)
label(src,noLab,box(164,508,196,552),'menu_arrow.png',.2)
bg=np.where(fr[...,None],B,bg)
for cy,n in rows[1:]:
    reg=box(210,cy-22,360,cy+22); m=ni.binary_dilation(reg&(L>.28),iterations=4)&reg
    B2=inpaint(bg,m,5); label(src,B2,reg,f'label_{n}.png',.12); bg=np.where(m[...,None],grain(B2,m,.006),bg)
# ---- CCTV ----
ap=lambda pts:(np.array([(630+x/3,340+y/3) for x,y in pts])*16).astype(np.int32)
scr=poly(ap([(106,190),(90,350),(82,700),(88,900),(100,1015),(128,1048),(600,1070),(1000,1086),(1238,1092),(1268,1072),(1280,900),(1290,600),(1283,300),(1275,152),(1252,125),(700,130),(300,162),(135,173)]))
X0,Y0,X1,Y1=650,375,1065,710
plate=bg.copy()
tm=np.zeros((H,W),bool)
for q in (box(676,404,750,436),box(918,394,1046,450)): tm|=ni.binary_dilation(q&(L>.62),iterations=3)&q
plate=inpaint(plate,tm,6)
out=scr<.98
plate=inpaint(plate,ni.binary_dilation(out,iterations=3)&box(X0-6,Y0-6,X1+6,Y1+6),4)
p=plate[Y0:Y1,X0:X1]
p=cv2.bilateralFilter(p,7,.10,3); p=ni.gaussian_filter(p,(1.2,.5,0))
save('cctv_plate.png',p)
save('cctv_mask.png',np.dstack([np.ones((Y1-Y0,X1-X0,3)),ni.gaussian_filter(scr,.7)[Y0:Y1,X0:X1]]))
bg=bg*(1-scr[...,None])+np.array([.05,.03,.035])*scr[...,None]
# ---- remove character from the background ----
m=ni.binary_dilation(ca>.02,iterations=9)
small=cv2.resize(bg,None,fx=.5,fy=.5,interpolation=cv2.INTER_AREA)
ms=cv2.resize(m.astype(np.uint8),None,fx=.5,fy=.5,interpolation=0)>0
ms=ni.binary_dilation(ms,iterations=1)
fill=cv2.inpaint((small*255).astype(np.uint8),ms.astype(np.uint8)*255,8,cv2.INPAINT_TELEA).astype(np.float32)/255
fill=cv2.resize(ni.gaussian_filter(fill,(3,3,0)),(W,H),interpolation=cv2.INTER_CUBIC)
cleanbg=np.where(m[...,None],grain(fill,m,.005),bg)
save('background.png',cleanbg)
# ---- character colour (un-premultiplied at the edges, padded right/bottom) ----
F=np.where((ca>.05)[...,None],np.clip((bg-cleanbg*(1-ca[...,None]))/np.maximum(ca[...,None],.05),0,1),0)
solid=ca>.9
idx=ni.distance_transform_edt(~solid,return_distances=False,return_indices=True)
near=src[idx[0],idx[1]]; F=np.where((ca>.35)[...,None],F,near)
ch=np.dstack([F,ca]).astype(np.float32)
CX,CY=960,0; PAD=56
ch=ch[:,CX:]
ch=np.pad(ch,((0,PAD),(0,PAD),(0,0)),mode='reflect')
save('guard.png',ch); print('guard',ch.shape)
np.save('dbg/ch.npy',ch); np.save('dbg/hair.npy',hair)
cmp=cleanbg*(1-ca[...,None])+F*ca[...,None]
cv2.imwrite('dbg/recomp.png',cmp*255)
chk=np.full((H,W,3),(.2,.6,.2)); chk=chk*(1-ca[...,None])+F*ca[...,None]; cv2.imwrite('dbg/char.png',chk[:,960:]*255)
