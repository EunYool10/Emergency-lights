# background.png 속 달력에서 숫자를 지우고 2001년 1~12월 숫자판을 같은 원근으로 그립니다.
# python calendar_2001.py background.png NotoSansKR-Medium.ttf calendar.png   (4열 3행, 왼쪽 위가 1월)
import sys, calendar
import numpy as np, cv2
from scipy import ndimage as ni
from PIL import Image, ImageDraw, ImageFont
bgp, fontp, outp = sys.argv[1:4]
X0, Y0, W, H = 690, 75, 220, 260
img = np.asarray(Image.open(bgp).convert('RGB')).astype(np.float32)[Y0:Y0+H, X0:X0+W] / 255
z = lambda x, y: (680 + x / 5 - X0, 60 + y / 5 - Y0)
quad = np.float32([z(92, 222), z(1125, 118), z(1125, 1315), z(92, 1370)])
S, FW, FH = 6, 1240, 1410
M = cv2.getPerspectiveTransform(np.float32([(0, 0), (FW, 0), (FW, FH), (0, FH)]), quad * S)
def warp(flat):
    big = cv2.warpPerspective(flat, M, (W * S, H * S), flags=cv2.INTER_LINEAR)
    return cv2.resize(big, (W, H), interpolation=cv2.INTER_AREA)
def area(x0, y0, x1, y1):
    f = np.zeros((FH, FW), np.float32); f[int(y0*FH):int(y1*FH), int(x0*FW):int(x1*FW)] = 1; return warp(f)
# 제목 뒤 그늘이 종이를 가린 왼쪽 아래
shade = np.zeros((H*S, W*S), np.uint8)
cv2.fillPoly(shade, [np.int32([np.array(z(*p)) * S for p in [(60, 1062), (214, 1064), (190, 1190), (160, 1380), (60, 1380)]])], 255)
shade = cv2.resize(shade, (W, H), interpolation=cv2.INTER_AREA).astype(np.float32) / 255
# 종이 바탕: 글자를 뺀 나머지로 채움
zone = np.maximum(area(.015, .30, .985, .985), area(.34, .04, .62, .215)) > .5
zone &= shade < .02
g = img[..., 1]
inside = (area(.008, .01, .992, .992) > .9) & (shade < .02)
def smooth(ok, s):
    w = ni.gaussian_filter(ok.astype(np.float32), s) + 1e-4
    return np.dstack([ni.gaussian_filter(img[..., i] * ok, s) / w for i in range(3)])
ok = inside.copy()
for _ in range(4):
    base = smooth(ok, 7); ok = inside & (g > base[..., 1] - .012)
ink = ni.binary_dilation(zone & ~ok, iterations=2) & zone
base = smooth(inside & ~ink, 5)
rest = inside & ~ink
res = (img - base)[rest]; tex = np.random.default_rng(3).normal(size=(H, W)); tex = ni.gaussian_filter(tex, .8); tex *= res.mean(1).std() / tex.std() * .8
soft = ni.gaussian_filter(ink.astype(np.float32), .7)[..., None]
paper = img * (1 - soft) + (base + tex[..., None]) * soft
dark = .27

def text(d, x, y, s, size, heavy):
    f = ImageFont.truetype(fontp, size)
    d.text((x * FW, y * FH), s, font=f, fill=255, anchor='mm', stroke_width=heavy, stroke_fill=255)
def month(m):
    layers = [Image.new('L', (FW, FH)) for _ in range(4)]
    head, black, red, line = [ImageDraw.Draw(i) for i in layers]
    text(head, .478, .102, str(m), 218, 5)
    weeks = calendar.Calendar(firstweekday=6).monthdayscalendar(2001, m)
    step = .142 if len(weeks) < 6 else .116
    for r, week in enumerate(weeks):
        y = .345 + r * step
        if r: line.line([(.06*FW, (y - step/2)*FH), (.95*FW, (y - step/2)*FH)], fill=255, width=4)
        for c, day in enumerate(week):
            if day: text(red if c == 0 else black, .105 + c * .1303, y, str(day), 104 if len(weeks) < 6 else 96, 2)
    a = [ni.gaussian_filter(warp(np.asarray(i, np.float32) / 255), .5) * (1 - shade) for i in layers]
    out = paper.copy()
    for mask, tint in zip(a, [(dark,)*3, (.50, .50, .53), (.86, .50, .56), (.86, .86, .88)]):
        out *= 1 - mask[..., None] * (1 - np.float32(tint))
    return out
sheet = np.vstack([np.hstack([month(r * 4 + c + 1) for c in range(4)]) for r in range(3)])
Image.fromarray((np.clip(sheet, 0, 1) * 255 + .5).astype(np.uint8)).save(outp)
