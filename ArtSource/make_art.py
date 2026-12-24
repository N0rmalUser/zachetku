"""Рисует всю пиксельную графику игры в Assets/Resources/Art.
Запуск:  python ArtSource/make_art.py      (нужны numpy и Pillow)
Серые спрайты (кожа, волосы, одежда) красятся в игре."""
import os, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources", "Art")
os.makedirs(OUT, exist_ok=True)
W, H = 120, 140
CX = 60
BAYER = np.array([[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]]) / 16.0
rng = np.random.default_rng(13)
random.seed(13)

def bayer(h, w): return np.tile(BAYER, (h//4+1, w//4+1))[:h, :w]
def L(w=W, h=H): 
    im = Image.new("L", (w, h), 0); return im, ImageDraw.Draw(im)
def m(im): return np.asarray(im) > 127
def blur(a, r): return np.asarray(Image.fromarray((a*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r)), float)/255
def dilate(a):
    b = a.copy(); b[1:] |= a[:-1]; b[:-1] |= a[1:]; b[:,1:] |= a[:,:-1]; b[:,:-1] |= a[:,1:]; return b
def erode(a): return ~dilate(~a)

def light(mask, r=6, base=.80, amp=1.5, levels=6, dither=.55):
    """Объём: размытая маска = высота, свет слева сверху, квантование с дизерингом."""
    h = blur(mask, r); gy, gx = np.gradient(h)
    l = base + amp*r*(gx*.55 + gy*.8)*.55
    b = (bayer(*mask.shape)-.5)*dither
    return np.clip(np.floor(l*levels+.5+b)/levels, .25, 1)

def new(w=W, h=H): return np.zeros((h, w, 4), np.uint8)
def put(img, mask, col):
    col = np.asarray(col); 
    if col.ndim == 1: img[mask, :3] = col[:3]
    else: img[mask, :3] = col[mask][:, :3]
    img[mask, 3] = 255
def gray(l): return np.clip(np.stack([l*255]*3, -1), 0, 255).astype(np.uint8)
def tint(l, c): return np.clip(np.stack([l*c[0], l*c[1], l*c[2]], -1), 0, 255).astype(np.uint8)
def form(img, mask, color=None, r=6, base=.8, amp=1.5, outline=.17, extra=None):
    l = light(mask, r, base, amp)
    if extra is not None: l = np.clip(l+extra, .2, 1)
    l = np.where(mask & ~erode(mask), outline, l)
    put(img, mask, gray(l) if color is None else tint(l, color))
def save(img, name):
    if isinstance(img, np.ndarray): img = Image.fromarray(img, "RGBA")
    img.save(os.path.join(OUT, name+".png"))

# ---------------------------------------------------------------- лицо
def rows(y0, y1, wf):
    a = np.zeros((H, W), bool)
    for y in range(y0, y1+1):
        w = wf((y-y0)/(y1-y0))
        if w > 0: a[y, int(round(CX-w)):int(round(CX+w))+1] = True
    return a
def cap(t, w, p=2.2): return w*max(0, 1-abs(1-t/.42)**p)**(1/p) if t < .42 else None
def face(kind):
    def wf(t):
        w, jaw, p = [(27,.80,2.6),(22,.86,3.2),(27,.95,5.0),(26,.45,2.0)][kind]
        c = cap(t, w)
        if c is not None: return c
        u = (t-.42)/.58
        if kind == 3: return w*(1-u**1.7*.80) if u < .97 else w*.1
        return w*(1-u**p*(1-0))**(1/2.0) if u < 1 else w*.25
    return rows(24, [92, 98, 91, 95][kind], wf)

def make_heads():
    for k in range(4):
        img = new(); f = face(k)
        n, d = L(); d.rectangle((49, 84, 71, 112), 255); d.polygon([(49,104),(71,104),(80,116),(40,116)], 255)
        neck = m(n); form(img, neck, r=5, base=.62)
        ew = [27,22,27,25][k]
        for s in (-1, 1):
            e, d = L(); x = CX+s*(ew+1); d.ellipse((x-5, 53, x+5, 69), 255); form(img, m(e), r=3, base=.74)
            put(img, m_ellipse(x-s, 61, 2, 4), gray(np.full((H,W), .5)))
        sh = np.zeros((H, W)); yy, xx = np.mgrid[:H, :W]
        sh -= .16*np.exp(-(((xx-49)/8.)**2+((yy-58)/5.)**2)) + .16*np.exp(-(((xx-71)/8.)**2+((yy-58)/5.)**2))
        sh -= .10*np.exp(-(((xx-60)/9.)**2+((yy-86)/2.)**2))
        form(img, f, r=8, base=.86, extra=sh)
        save(img, f"head_{k}")

def m_ellipse(cx, cy, rx, ry, w=W, h=H):
    yy, xx = np.mgrid[:h, :w]; return ((xx-cx)/(rx+.3))**2+((yy-cy)/(ry+.3))**2 <= 1

def make_eyes():
    white, dark = (226,222,206), (30,24,28)
    spec = [(11,6,5,3),(11,6,2,2),(11,6,4,3),(14,4,3,2),(11,6,4,3)]   # dx, rx, ry, радиус радужки
    for k, (dx, rx, ry, ir) in enumerate(spec):
        for closed in (False, True):
            img = new(); iris = new()
            for s in (-1, 1):
                x, y = CX+s*dx, 58
                sc = m_ellipse(x, y, rx, ry)
                if closed:
                    ln = np.zeros((H,W),bool); ln[y+1, x-rx+1:x+rx] = True; put(img, ln, dark)
                else:
                    put(img, dilate(sc), dark); put(img, sc, white)
                    ii = m_ellipse(x, y, ir, ir) & sc; put(iris, ii, (235,235,235))
                    put(iris, m_ellipse(x, y, max(ir-2,0), max(ir-2,0)) & sc, dark)
                    g = np.zeros((H,W),bool); g[y-1, x-1] = True; put(iris, g & sc, (255,255,255))
                    if k == 1: put(img, sc & (np.mgrid[:H,:W][0] < y), (120,96,90))
                if k == 2:   # мешки
                    for o in (0, 2):
                        b = np.zeros((H,W),bool); b[y+ry+2+o, x-4+o//2:x+5-o//2] = True; put(img, b, (112,82,96))
                if k == 4:   # ресницы
                    for i in range(3):
                        px = np.zeros((H,W),bool); px[y-ry-1-i%2, x+s*(3+i*2)] = True; px[y-ry, x+s*(4+i)] = True; put(img, px, dark)
            save(img, f"eyes_{k}"+("_closed" if closed else ""))
            if not closed: save(iris, f"iris_{k}")
    # брови (красятся в цвет волос)
    for k in range(3):
        img = new(); im, d = L()
        for s in (-1, 1):
            x = CX+s*11
            if k == 0: d.line((x-6, 49, x+6, 49), 255, 2)
            if k == 1: d.line((x-s*6, 51, x+s*6, 47), 255, 3)
            if k == 2: d.line((x-s*6, 46, x+s*6, 50), 255, 2)
        put(img, m(im), gray(np.full((H,W), .62))); save(img, f"brows_{k}")
    # глаза двойника на портрете: чуть разъехались зрачки
def make_noses():
    for k in range(5):
        img = new(); im, d = L()
        if k == 0: d.polygon([(58,60),(62,60),(65,71),(55,71)], 255); d.ellipse((54,67,66,74), 255)
        if k == 1: d.ellipse((52,64,68,76), 255); d.rectangle((58,58,62,68), 255)
        if k == 2: d.polygon([(58,57),(62,57),(64,79),(56,79)], 255); d.ellipse((55,74,65,81), 255)
        if k == 3: d.ellipse((57,67,63,72), 255)
        if k == 4: d.polygon([(58,56),(62,56),(71,70),(68,75),(56,74)], 255)
        a = m(im); l = light(a, 3, .84, 1.3)
        edge = a & ~erode(a); yy, xx = np.mgrid[:H,:W]
        l = np.where(edge & ((xx > 61) | (yy > 70)), .48, l)
        put(img, a, gray(l))
        ny = [73,74,80,71,74][k]
        for x in ((57,63) if k != 4 else (61,66)): 
            p = np.zeros((H,W),bool); p[ny-1, x:x+2] = True; put(img, p, gray(np.full((H,W), .30)))
        save(img, f"nose_{k}")

def make_mouths():
    lip, dark, teeth = (150,72,70), (48,20,28), (222,214,190)
    for k in range(5):
        for talk in (False, True):
            img = new(); im, d = L(); y = 84
            if talk:
                rx = [6,8,5,7,6][k]
                put(img, m_ellipse(CX, y, rx+1, 4), lip); put(img, m_ellipse(CX, y, rx, 3), dark)
                t = np.zeros((H,W),bool); t[y-2, CX-rx+2:CX+rx-1] = True; put(img, t, teeth)
            else:
                if k == 0: d.line((53,y,67,y), 255, 1)
                if k == 1: d.arc((49,y-8,71,y+3), 20, 160, 255, 1)
                if k == 2: d.arc((52,y-1,68,y+9), 200, 340, 255, 1)
                if k == 3: d.line((52,y+1,60,y+1), 255, 1); d.line((60,y+1,69,y-2), 255, 1)
                if k == 4:
                    put(img, m_ellipse(CX, y, 8, 3), (172,72,78))
                    d.line((53,y,67,y), 255, 1)
                put(img, m(im), dark)
                p = np.zeros((H,W),bool); p[y+3, 56:65] = True; put(img, p, (120,70,66))
            save(img, f"mouth_{k}"+("_talk" if talk else ""))

# ---------------------------------------------------------------- волосы
def strands(a, n=.10):
    s = np.zeros((H,W)); 
    for x in range(W): s[:, x] = rng.uniform(-n, n)
    return np.roll(s, 0)
def hair(name, front, back=None):
    img = new(); a = m(front); form(img, a, r=5, base=.74, amp=1.8, extra=strands(a)); save(img, f"hair_{name}")
    img = new()
    if back is not None: b = m(back); form(img, b, r=6, base=.55, amp=1.2, extra=strands(b))
    save(img, f"hair_{name}_back")
def capmask(d, y=47, x0=31, x1=89, top=17):
    d.pieslice((x0, top, x1, y*2-top), 180, 360, 255)
def cut(d, pts): d.polygon(pts, 0)
def make_hair():
    f,d = L(); capmask(d,48); cut(d,[(37,50),(40,38),(80,38),(83,50)]); hair("0", f)                       # короткая
    f,d = L(); capmask(d,50,30,90,14); cut(d,[(37,52),(42,42),(66,34),(80,42),(83,52)]); hair("1", f)      # пробор
    f,d = L(); capmask(d,46)                                                                               # ёжик
    for i in range(9): x=33+i*6.6; d.polygon([(x-5,36),(x+(i-4)*1.3,8+abs(i-4)*2),(x+6,36)],255)
    cut(d,[(38,50),(41,39),(79,39),(82,50)]); hair("2", f)
    f,d = L(); capmask(d,52,29,91,14); d.rectangle((30,46,37,62),255); d.rectangle((83,46,90,62),255); cut(d,[(38,64),(38,48),(82,48),(82,64)]); hair("3", f)  # горшок
    f,d = L()                                                                                              # кудри
    for i in range(70):
        a = math.pi+math.pi*rng.random(); r = rng.uniform(22,31); x=CX+math.cos(a)*r*1.05; y=44+math.sin(a)*r; d.ellipse((x-6,y-6,x+6,y+6),255)
    cut(d,[(39,56),(41,42),(60,38),(79,42),(81,56)]); hair("4", f)
    f,d = L(); capmask(d,40,33,87,19); cut(d,[(36,44),(41,34),(79,34),(84,44)]); hair("5", f)              # почти лысый
    f,d = L(); d.polygon([(52,34),(50,6),(60,2),(70,6),(68,34)],255); hair("6", f)                         # ирокез
    def back(y,w=36):
        b,e = L(); e.pieslice((CX-w,14,CX+w,92),180,360,255); e.rectangle((CX-w,52,CX+w,y),255); e.ellipse((CX-w,y-8,CX+w,y+8),255); return b
    f,d = L(); capmask(d,50,27,93,14); d.rectangle((27,48,35,96),255); d.rectangle((85,48,93,96),255); cut(d,[(38,56),(60,29),(82,56)]); hair("7", f, back(116))   # длинные
    f,d = L(); capmask(d,51,27,93,14); d.rectangle((27,48,36,80),255); d.rectangle((84,48,93,80),255); cut(d,[(38,82),(38,45),(82,45),(82,82)]); hair("8", f, back(78,35)) # каре
    f,d = L(); capmask(d,47,30,90,16); d.ellipse((46,0,74,24),255); cut(d,[(37,52),(44,36),(76,36),(83,52)]); hair("9", f)                                           # пучок
    f,d = L(); capmask(d,49,29,91,15); cut(d,[(38,54),(50,34),(82,46),(83,54)])                                                                                    # косы
    b,e = L()
    for s in (-1,1):
        for i in range(8): x=CX+s*(33+(i%2)); e.ellipse((x-6,60+i*8,x+6,71+i*8),255)
    hair("10", f, b)
    f,d = L(); capmask(d,48,30,90,14); d.polygon([(34,36),(86,30),(84,50),(74,43),(66,52),(56,43),(47,51),(38,44)],255); hair("11", f)                             # рваная чёлка

def make_extras():
    for k in range(3):   # борода/усы
        img = new(); im, d = L()
        if k == 0: d.polygon([(50,80),(60,77),(70,80),(68,82),(60,80),(52,82)], 255)
        if k == 1: 
            a = face(0) & (np.mgrid[:H,:W][0] > 74) & ~m_ellipse(CX, 81, 11, 8)
            a &= (np.indices((H,W)).sum(0) % 2 == 0); put(img, a, gray(np.full((H,W), .55))); save(img, "beard_1"); continue
        if k == 2: d.ellipse((52,88,68,100), 255); d.polygon([(50,80),(60,77),(70,80),(68,82),(60,80),(52,82)], 255)
        form(img, m(im), r=3, base=.75); save(img, f"beard_{k}")
    for k in range(3):   # очки
        img = new(); im, d = L()
        for s in (-1,1):
            x = CX+s*12
            if k == 0: d.ellipse((x-10,48,x+10,68), outline=255, width=2)
            if k == 1: d.rectangle((x-10,51,x+10,66), outline=255, width=2)
            if k == 2: d.polygon([(x-10,52),(x+10,52),(x+7,66),(x-7,66)], outline=255, width=2)
            d.line((x+s*10,56,x+s*17,55), 255, 2)
        d.line((58,57,62,57), 255, 2)
        gl = np.zeros((H,W),bool)
        for s in (-1,1):
            for i in range(4): gl[53+i, CX+s*12-5+4-i] = True
        put(img, gl, (240,240,235)); put(img, m(im), [(34,30,40),(66,40,30),(120,30,44)][k]); save(img, f"glasses_{k}")
    marks = {0:[(74,76)],1:[(45,72),(46,73)],2:[(66,42)]}
    for k, ps in marks.items():      # родинки
        img = new(); a = np.zeros((H,W),bool)
        for x,y in ps: a |= m_ellipse(x,y,1.4,1.4)
        put(img, a, (62,34,30)); save(img, f"mark_{k}")
    img = new(); im,d = L(); d.line((76,50,70,74),255,1); a=m(im); put(img,dilate(a),(176,104,100)); put(img,a,(120,52,56)); save(img,"mark_3")   # шрам
    img = new(); im,d = L()
    for _ in range(26): 
        s = random.choice((-1,1)); x,y = CX+s*random.randint(6,20), random.randint(66,74); d.point((x,y),255)
    put(img, m(im), (164,98,72)); save(img, "mark_4")                                                                                            # веснушки
    img = new(); a = m_ellipse(87,62,3,3); put(img, dilate(a), (20,20,24)); put(img, a, (70,74,86))
    im,d = L(); d.line((88,65,90,78,84,104),255,1); put(img,m(im),(24,24,30)); p=m_ellipse(87,61,0,0); put(img,p,(255,60,50)); save(img,"earpiece")

# ---------------------------------------------------------------- одежда
def torso(d, sh=48, y=108):
    d.polygon([(CX-14,y-4),(CX+14,y-4),(CX+sh-8,y+8),(CX+sh,y+18),(CX+sh+3,140),(CX-sh-3,140),(CX-sh,y+18),(CX-sh+8,y+8)],255)
def ln(img, pts, c, w=1):
    im,d = L(); d.line(pts,255,w); put(img, m(im) & (img[...,3]>0), c)
def make_bodies():
    for k in range(6):
        img = new(); im,d = L(); torso(d, [48,44,47,49,43,46][k]); a = m(im)
        form(img, a, r=8, base=.78, amp=1.4)
        dk = gray(np.full((H,W),.32)); md = gray(np.full((H,W),.55))
        if k == 0:   # худи
            c,e = L(); e.ellipse((34,94,86,122),255); e.ellipse((44,92,76,112),0); form(img, m(c), r=4, base=.66); 
            ln(img,[(54,114),(53,130)],(230,226,210),1); ln(img,[(66,114),(67,127)],(230,226,210),1)
            ln(img,[(CX-30,140),(CX-32,126)],dk); ln(img,[(CX+30,140),(CX+32,126)],dk)
        if k == 1:   # рубашка с галстуком
            c,e = L(); e.polygon([(48,100),(60,112),(46,120)],255); e.polygon([(72,100),(60,112),(74,120)],255); form(img,m(c),r=3,base=.95)
            c,e = L(); e.polygon([(56,110),(64,110),(62,117),(67,140),(53,140),(58,117)],255); form(img,m(c),(150,44,48),r=3)
        if k == 2:   # свитер
            c,e = L(); e.rounded_rectangle((46,98,74,111),4,255); form(img,m(c),r=3,base=.7)
            for y in range(116,140,6):
                for x in range(16,104,6): ln(img,[(x,y),(x+3,y+3),(x+6,y)],md)
        if k == 3:   # куртка поверх футболки
            c,e = L(); e.polygon([(48,104),(72,104),(68,140),(52,140)],255); form(img,m(c),(214,208,190),r=4)
            ln(img,[(48,104),(52,140)],dk,3); ln(img,[(72,104),(68,140)],dk,3); ln(img,[(30,124),(42,124)],dk)
        if k == 4:   # футболка с надписью
            c,e = L(); e.ellipse((46,98,74,112),255); put(img,m(c)&~m_ellipse(60,102,12,7),dk)
            c,e = L(); e.rectangle((47,122,73,134),255); put(img,m(c),(226,220,196)); ln(img,[(50,126),(70,126)],(40,36,40)); ln(img,[(50,130),(64,130)],(40,36,40))
        if k == 5:   # пиджак
            c,e = L(); e.polygon([(47,102),(73,102),(60,134)],255); form(img,m(c),(222,218,204),r=4)
            for s in (-1,1):
                c,e = L(); e.polygon([(CX+s*13,102),(CX+s*21,110),(CX+s*15,118),(CX,138),(CX+s*2,130)],255); form(img,m(c),r=3,base=.62)
        save(img, f"body_{k}")

# ---------------------------------------------------------------- фурри
def make_furry(kinds=None):
    kinds = kinds or {"fox":((214,112,46),(240,226,204),(66,40,38)),"wolf":((112,126,150),(214,218,224),(48,52,66)),"cat":((128,92,150),(236,208,226),(60,40,74))}
    for n,(c,belly,dark) in kinds.items():
        img = new(); yy,xx = np.mgrid[:H,:W]; fuzz = rng.uniform(-.09,.09,(H,W))
        im,d = L(); d.ellipse((86,64,116,128),255); d.ellipse((74,104,112,140),255); form(img,m(im),c,r=6,extra=fuzz)
        im,d = L(); d.ellipse((94,60,114,86),255); form(img,m(im)&(img[...,3]>0),belly,r=4,extra=fuzz)
        im,d = L(); d.rectangle((CX-17,84,CX+17,112),255); form(img,m(im),c,r=6,base=.6,extra=fuzz)
        im,d = L(); torso(d,40,110); form(img,m(im),(74,92,82),r=7)
        for s in (-1,1):
            im,d = L(); w = 15 if n!="cat" else 12
            d.polygon([(CX+s*8,34),(CX+s*(20+w//2),0 if n!="cat" else 8),(CX+s*34,42)],255); form(img,m(im),c,r=4,extra=fuzz)
            im,d = L(); d.polygon([(CX+s*15,32),(CX+s*25,10 if n!="cat" else 16),(CX+s*30,36)],255); form(img,m(im),dark if n=="wolf" else (222,150,150),r=3)
        head = m_ellipse(CX,60,36,32)
        im,d = L()
        for s in (-1,1):
            for i in range(4): y=58+i*9; d.polygon([(CX+s*28,y-7),(CX+s*(44-i*3),y+5),(CX+s*24,y+8)],255)
        form(img, head|m(im), c, r=8, extra=fuzz)
        form(img, m_ellipse(CX-20,75,16,14)|m_ellipse(CX+20,75,16,14)|m_ellipse(CX,82,18,13), belly, r=6, outline=.8, extra=fuzz)
        form(img, m_ellipse(CX,78,15,12), belly, r=5, extra=fuzz*.5)
        put(img, m_ellipse(CX,70,6,4), dark); put(img, m_ellipse(CX-2,69,1,0), (240,240,240))
        im,d = L(); d.arc((CX-13,68,CX,86),20,150,255,1); d.arc((CX,68,CX+13,86),30,160,255,1); d.line((CX,74,CX,79),255,1); put(img,m(im),dark)
        put(img, m_ellipse(CX+3,89,4,3), (222,96,110))
        for s in (-1,1):
            put(img, m_ellipse(CX+s*16,54,10,10), dark); put(img, m_ellipse(CX+s*16,54,9,9), (246,244,232))
            put(img, m_ellipse(CX+s*15,55,6,7), {"fox":(60,140,90),"wolf":(210,160,40),"cat":(60,170,190)}.get(n,(196,140,60))); put(img, m_ellipse(CX+s*15,55,3,5), (16,14,20))
            put(img, m_ellipse(CX+s*15-3,51,2,2), (255,255,255)); put(img, m_ellipse(CX+s*13,58,1,1), (255,255,255))
        for s in (-1,1):   # лапки
            p = m_ellipse(CX+s*22,128,10,9); form(img,p,c,r=4,extra=fuzz)
            for i in (-1,0,1): put(img, m_ellipse(CX+s*22+i*5,124,1,2), (238,150,160))
            put(img, m_ellipse(CX+s*22,130,4,3), (238,150,160))
        im,d = L(); d.rectangle((CX-16,101,CX+16,106),255); form(img,m(im),(170,40,52),r=2); put(img,m_ellipse(CX,109,4,4),(224,184,70)); put(img,m_ellipse(CX,111,1,1),(60,40,20))
        save(img, f"furry_{n}")

# ---------------------------------------------------------------- крупные планы 100x56
def make_closeups():
    CW,CH = 100,56
    def base(): 
        img = new(CW,CH); img[...,:3] = tint(np.clip(.78+(bayer(CH,CW)-.5)*.08,0,1),(214,168,138)); img[...,3]=255; return img
    def eyes(name, kind):
        img = base()
        for cx in (27,73):
            sc = m_ellipse(cx,29,18,11,CW,CH)
            put(img,m_ellipse(cx,29,21,14,CW,CH),(176,126,104)); put(img,dilate(sc),(44,26,28)); put(img,sc,(232,226,210))
            if kind=="red":
                im,d = L(CW,CH)
                for _ in range(12):
                    a=random.uniform(0,6.28); d.line((cx+17*math.cos(a),29+11*math.sin(a),cx+9*math.cos(a+.2),29+6*math.sin(a+.2)),255,1)
                put(img,m(im)&sc,(200,70,64))
            put(img,m_ellipse(cx,29,8,8,CW,CH),(74,96,84)); put(img,m_ellipse(cx,29,6,6,CW,CH),(110,140,116))
            if kind=="odd":
                for ox,oy in ((-3,-3),(3,-2),(0,4)): put(img,m_ellipse(cx+ox,29+oy,1.6,1.6,CW,CH),(10,8,12))
            else: put(img,m_ellipse(cx,29,3,3,CW,CH),(14,10,14))
            put(img,m_ellipse(cx-3,26,1,1,CW,CH),(255,255,255))
            im,d = L(CW,CH); d.arc((cx-22,8,cx+22,44),205,335,255,3); put(img,m(im),(70,44,38))
        save(img,name)
    eyes("close_eyes_ok",""); eyes("close_eyes_red","red"); eyes("close_eyes_odd","odd")
    def teeth(name, kind):
        img = base(); mo = m_ellipse(50,28,40,19,CW,CH); put(img,m_ellipse(50,28,44,23,CW,CH),(170,84,82)); put(img,mo,(52,18,26))
        im,d = L(CW,CH); g,e = L(CW,CH)
        if kind=="odd":
            for r,(y0,y1) in enumerate(((10,20),(18,27),(29,38),(36,46))):
                for x in range(10+r%2*3,92,6): d.polygon([(x,y0 if r<2 else y1),(x+5,y0 if r<2 else y1),(x+2,y1 if r<2 else y0)],255)
        else:
            for x in range(14,86,9): d.rounded_rectangle((x,14,x+7,26),2,255); d.rounded_rectangle((x+1,31,x+6,41),2,255)
            if kind=="braces":
                e.line((12,20,88,20),255,1); e.line((12,36,88,36),255,1)
                for x in range(14,86,9): e.rectangle((x+2,18,x+5,22),255); e.rectangle((x+2,34,x+5,38),255)
        put(img,m(im)&mo,(232,224,196)); put(img,m(g)&mo,(96,116,140)); save(img,name)
    teeth("close_teeth_ok",""); teeth("close_teeth_braces","braces"); teeth("close_teeth_odd","odd")
    def hand(name, kind):
        img = new(CW,CH); img[...,:3]=(58,66,60); img[...,3]=255; n = 7 if kind=="odd" else 5
        im,d = L(CW,CH); d.rounded_rectangle((26,18,62,60),10,255); d.line((28,44,10,28),255,9); d.ellipse((5,23,15,33),255)
        k = n-1
        for i in range(k):
            x = 30+i*(28/(k-1)); tx = x+(i-(k-1)/2)*3.2; ty = [8,3,2,6][i] if k==4 else [9,4,1,1,3,8][i]; w = 8 if k==4 else 5
            d.line((x,26,tx,ty+3),255,w); d.ellipse((tx-w/2,ty,tx+w/2,ty+w),255)
        d.rectangle((30,48,60,56),255); a = m(im); l = light(a,4,.86,1.5); l = np.where(a&~erode(a),.3,l); put(img,a,tint(l,(228,180,150)))
        im,d = L(CW,CH); d.arc((30,26,62,60),200,300,255,1); d.arc((34,20,70,46),100,170,255,1); put(img,m(im)&a,(176,116,98))
        if kind=="ink":
            for x,y,r in ((40,34,4),(46,38,3),(52,30,2),(36,42,2)): put(img,m_ellipse(x,y,r,r,CW,CH)&a,(48,60,130))
        if kind=="cheat":
            im,d = L(CW,CH)
            for i,y in enumerate(range(26,50,3)):
                x=31
                while x<58: q=random.randint(1,4); d.line((x,y,min(x+q,58),y),255,1); x+=q+2
            put(img,m(im)&a,(30,34,110))
        im,d = L(CW,CH); d.rectangle((70,30,96,36),255)
        save(img,name)
    for k,n in (("","ok"),("ink","ink"),("cheat","cheat"),("odd","odd")): hand("close_hands_"+n,k)

# ---------------------------------------------------------------- окружение
def noise_fill(w,h,c,amp=.05,grad=0):
    l = 1+rng.normal(0,amp*.4,(h,w))+(np.linspace(0,-grad,h)[:,None]); q=np.floor(l*24+bayer(h,w))/24
    a = new(w,h); a[...,:3]=tint(q,c); a[...,3]=255; return a
def rect(a,x0,y0,x1,y1,c): a[max(y0,0):y1+1,max(x0,0):x1+1,:3]=c; a[max(y0,0):y1+1,max(x0,0):x1+1,3]=255
def framed(a,x0,y0,x1,y1,c,edge,hi):
    rect(a,x0,y0,x1,y1,edge); rect(a,x0+1,y0+1,x1-1,y1-1,c); rect(a,x0+1,y0+1,x1-1,y0+1,hi); rect(a,x0+1,y0+1,x0+1,y1-1,hi)
def make_room():
    w,h = 272,160; a = noise_fill(w,h,(158,152,122),.06,.18)
    lo = noise_fill(w,62,(70,96,82),.07,.25); a[98:160]=lo; rect(a,0,96,w-1,98,(44,58,50)); rect(a,0,95,w-1,95,(186,180,148))
    for _ in range(9):   # потёки и трещины
        x=random.randint(0,w-1); y=random.randint(0,30)
        for i in range(random.randint(8,34)): 
            x=min(max(x+random.choice((-1,0,0,1)),0),w-1); a[min(y+i,94),x,:3]=(a[min(y+i,94),x,:3]*.84).astype(np.uint8)
    # дверь слева
    framed(a,8,36,54,159,(92,62,42),(38,26,22),(126,88,58)); framed(a,14,44,48,86,(80,52,36),(50,32,26),(108,74,50)); framed(a,14,96,48,146,(80,52,36),(50,32,26),(108,74,50))
    rect(a,44,90,47,93,(206,176,92)); framed(a,22,26,40,34,(206,200,176),(44,40,38),(232,228,208))
    im=Image.fromarray(a); d=ImageDraw.Draw(im); d.line((25,29,37,29),fill=(60,50,50)); d.line((25,31,34,31),fill=(60,50,50))
    # доска
    d.rectangle((70,14,186,78),fill=(70,46,34)); d.rectangle((71,15,185,16),fill=(124,86,58)); d.rectangle((74,18,182,74),fill=(34,56,48)); d.rectangle((70,78,186,81),fill=(98,68,46))
    ch=(150,170,154)
    for (x,y,ww) in ((80,24,40),(80,30,28),(80,36,46)):
        xx=x
        while xx<x+ww: q=random.randint(2,6); d.line((xx,y+random.randint(-1,1),xx+q,y),fill=ch); xx+=q+3
    d.arc((144,26,176,58),0,360,fill=ch); d.line((160,42,174,34),fill=ch); d.line((160,42,160,26),fill=ch); d.line((140,64,178,64),fill=(110,132,118))
    d.line((82,60,82,46),fill=ch); d.line((82,60,110,60),fill=ch); d.line((84,58,92,50,98,54,108,44),fill=(206,150,120))
    d.rectangle((120,79,126,80),fill=(230,228,214)); d.rectangle((134,78,146,80),fill=(184,140,70))
    # окно справа: вечер, снег
    d.rectangle((212,10,264,90),fill=(196,190,168)); d.rectangle((212,10,264,10),fill=(226,222,200))
    for y in range(14,87): 
        t=(y-14)/73; d.line((216,y,260,y),fill=(int(38+44*t),int(52+48*t),int(84+42*t)))
    for (x,ty) in ((216,60),(228,52),(240,64),(250,56)): 
        d.rectangle((x,ty,x+10,86),fill=(30,36,52))
        for wy in range(ty+3,84,5):
            for wx in (x+2,x+6):
                if random.random()<.55: d.rectangle((wx,wy,wx+1,wy+1),fill=(226,184,92))
    for _ in range(50): d.point((random.randint(216,260),random.randint(14,86)),fill=(214,222,232))
    d.rectangle((237,14,239,86),fill=(196,190,168)); d.rectangle((216,40,260,41),fill=(196,190,168)); d.rectangle((208,90,268,94),fill=(210,204,182)); d.rectangle((208,94,268,94),fill=(110,106,92))
    for x in range(214,264,6): d.rectangle((x,104,x+3,140),fill=(188,184,166)); d.line((x+4,104,x+4,140),fill=(84,88,80))   # батарея
    # часы
    d.ellipse((189,16,209,36),fill=(44,38,36)); d.ellipse((191,18,207,34),fill=(224,218,196));
    # портрет учёного
    d.rectangle((52+6,16,66,34),fill=(120,84,40)); d.rectangle((60,18,64,32),fill=(70,64,60)); d.rectangle((61,21,63,24),fill=(200,170,140)); 
    save(np.asarray(im).copy(),"room")
    # стол на переднем плане
    f = noise_fill(w,24,(112,74,46),.09,.3); f[0,:,:3]=(170,120,76); f[1,:,:3]=(142,98,62); f[9,:,:3]=(48,30,24); f[10:,:,:3]=(f[10:,:,:3]*.62).astype(np.uint8); save(f,"counter")
def make_desk():
    w,h=208,270; a=new(w,h); a[...,3]=255
    for x0 in range(0,w,26):
        c=np.array((88,58,40))*rng.uniform(.86,1.08); xs=np.arange(26); 
        for x in range(x0,min(x0+26,w)):
            n=np.convolve(rng.normal(0,1,h+16),np.ones(17)/17,"valid")[:h]*.14
            a[:,x,:3]=np.clip(np.floor((1+n+rng.uniform(-.05,.05))*20+bayer(h,w)[:,x])/20*c[None,:].T,0,255).T.astype(np.uint8)
        a[:,x0,:3]=(44,28,24)
    im=Image.fromarray(a); d=ImageDraw.Draw(im); 
    d.ellipse((150,226,186,262),outline=(66,42,32),width=2); save(np.asarray(im).copy(),"desk")
    c=noise_fill(272,110,(52,56,54),.08,.25); c[0:2,:,:3]=(92,98,92); c[2:3,:,:3]=(24,26,26); save(c,"console")
def make_title():
    w,h=480,270; a=noise_fill(w,h,(74,80,66),.08,.5)
    a[176:]=noise_fill(w,h-176,(38,54,48),.09,.5); rect(a,0,174,w-1,176,(28,34,32)); im=Image.fromarray(a); d=ImageDraw.Draw(im)
    d.polygon([(0,232),(w,232),(w,h),(0,h)],fill=(34,28,28))
    for x in range(0,w,40): d.line((x,232,x*1.3-72,h),fill=(24,20,22))
    # открытая дверь со светом
    d.rectangle((318,60,422,234),fill=(40,26,22)); d.rectangle((324,66,416,234),fill=(236,198,112)); d.polygon([(324,234),(416,234),(452,h),(270,h)],fill=(132,104,64))
    d.rectangle((336,40,404,56),fill=(206,200,176)); d.line((344,46,396,46),fill=(60,50,50),width=2); d.line((344,51,380,51),fill=(60,50,50))
    # силуэт преподавателя за столом
    d.rectangle((340,186,406,234),fill=(66,40,30)); d.rectangle((336,182,410,188),fill=(92,58,40)); d.polygon([(352,182),(356,146),(368,138),(380,138),(392,146),(396,182)],fill=(30,24,30)); d.ellipse((362,112,386,142),fill=(30,24,30)); d.rectangle((358,120,390,122),fill=(30,24,30))
    d.rectangle((345,170,356,182),fill=(214,208,190))
    # очередь
    for i,x in enumerate((286,250,214,176,138,100,60,20)):
        hh=random.randint(-10,8); c=(16+i,18+i,22+i); y=138+hh
        d.ellipse((x-13,y-16,x+13,y+16),fill=c); d.polygon([(x-22,y+40),(x-10,y+16),(x+10,y+16),(x+22,y+40),(x+20,236),(x-20,236)],fill=c)
        if i==3: d.polygon([(x-13,y-8),(x-12,y-32),(x-1,y-14)],fill=c); d.polygon([(x+13,y-8),(x+12,y-32),(x+1,y-14)],fill=c); d.ellipse((x+14,y+50,x+36,y+92),fill=c)
        if i==5: 
            for s in (-1,1): d.ellipse((x+s*5-2,y-3,x+s*5+2,y+1),fill=(236,230,200)); 
        if i in (1,6): d.polygon([(x-14,y),(x-17,y+36),(x+17,y+36),(x+14,y)],fill=c)
    for x in (70,190): d.rectangle((x,8,x+54,12),fill=(214,220,190)); d.rectangle((x,6,x+54,7),fill=(60,62,56))
    a=np.asarray(im).copy(); yy,xx=np.mgrid[:h,:w]; dist=np.hypot((xx-370)/260,(yy-150)/170); k=np.clip(1.15-dist*.6,.3,1); k=np.floor(k*12+bayer(h,w))/12
    a[...,:3]=np.clip(a[...,:3]*k[...,None],0,255).astype(np.uint8); save(a,"title")
def make_props():
    # тряпка
    w,h=56,44; im,d=L(w,h); d.polygon([(6,10),(18,4),(32,8),(46,4),(52,16),(48,28),(50,40),(38,34),(28,42),(18,34),(8,38),(10,24)],255); a=new(w,h)
    form(a,m(im),(134,126,92),r=4,extra=rng.uniform(-.12,.12,(h,w)))
    for x,y,r in ((16,16,5),(34,20,6),(26,30,4),(42,14,3)): put(a,m_ellipse(x,y,r,r*.7,w,h)&m(im),(76,62,40))
    for x,y in ((20,12),(38,28),(30,16)): put(a,m_ellipse(x,y,1,1,w,h),(104,132,58))
    save(a,"rag")
    # телефон
    w,h=52,36; a=new(w,h); im,d=L(w,h); d.polygon([(8,16),(44,16),(50,34),(2,34)],255); form(a,m(im),(150,34,38),r=4); put(a,m_ellipse(26,25,8,6,w,h),(222,214,190)); put(a,m_ellipse(26,25,3,2,w,h),(90,24,28))
    im,d=L(w,h); d.rounded_rectangle((4,5,48,12),3,255); d.rounded_rectangle((1,4,13,17),4,255); d.rounded_rectangle((39,4,51,17),4,255); form(a,m(im),(178,42,44),r=3); save(a,"phone")
    # кот
    w,h=130,64; a=new(w,h); fz=rng.uniform(-.08,.08,(h,w)); im,d=L(w,h); d.arc((78,16,128,62),-60,120,255,9); form(a,m(im),(108,100,96),r=4,extra=fz)
    form(a,m_ellipse(66,42,46,20,w,h),(122,114,108),r=8,extra=fz)
    for x in range(44,104,11):
        im,d=L(w,h); d.arc((x-10,20,x+6,54),-60,50,255,3); put(a,m(im)&m_ellipse(66,42,43,17,w,h),(72,66,66))
    im,d=L(w,h); d.polygon([(8,18),(8,1),(22,10)],255); d.polygon([(44,18),(44,1),(30,10)],255); form(a,m(im),(122,114,108),r=3)
    form(a,m_ellipse(26,25,21,17,w,h),(130,122,114),r=6,extra=fz); 
    im,d=L(w,h); d.arc((11,18,21,27),10,170,255,2); d.arc((31,18,41,27),10,170,255,2); d.arc((20,28,26,35),0,150,255,1); d.arc((26,28,32,35),30,180,255,1)
    d.line((2,29,12,30),255,1); d.line((40,30,50,29),255,1); d.line((3,34,12,33),255,1); d.line((40,33,49,34),255,1); put(a,m(im),(40,32,36)); put(a,m_ellipse(26,28,2,1,w,h),(206,120,120))
    for y in (10,13): 
        for x in (22,26,30): put(a,m_ellipse(x,y,0,1,w,h),(72,66,66))
    form(a,m_ellipse(34,56,11,5,w,h),(222,214,204),r=3); form(a,m_ellipse(58,58,11,5,w,h),(222,214,204),r=3); save(a,"cat")
    # электрощиток
    w,h=26,32; a=new(w,h); framed(a,0,0,25,31,(118,124,116),(32,34,34),(160,166,154)); rect(a,4,18,21,27,(40,42,44)); rect(a,6,20,9,25,(190,50,44)); rect(a,12,20,15,25,(190,50,44)); rect(a,18,20,20,25,(60,150,80))
    im=Image.fromarray(a); d=ImageDraw.Draw(im); d.polygon([(14,4),(9,11),(13,11),(11,16),(17,9),(13,9)],fill=(230,190,60)); save(np.asarray(im).copy(),"fuse")
    # клок шерсти, клякса, кружка
    w,h=40,30; a=new(w,h); im,d=L(w,h)
    for i in range(34): t=random.uniform(0,6.28); q=random.uniform(6,14); d.arc((20-q,15-q*.7,20+q,15+q*.7),math.degrees(t),math.degrees(t)+60,255,1)
    put(a,m(im),(206,120,60)); save(a,"fur")
    w,h=32,32; a=new(w,h); k=m_ellipse(16,16,8,7,w,h)
    for i in range(9): t=i*.7; k|=m_ellipse(16+math.cos(t)*(10+i%3*2),16+math.sin(t)*(10+i%3),2+i%2,2,w,h)
    put(a,k,(92,84,50)); put(a,m_ellipse(13,13,3,2,w,h),(134,126,80)); save(a,"splat")
    w,h=24,24; a=new(w,h); im,d=L(w,h); d.ellipse((14,7,23,18),outline=255,width=2); d.rounded_rectangle((3,4,17,22),2,255); form(a,m(im),(220,212,190),r=3); put(a,m_ellipse(10,6,5,1,w,h),(70,42,28)); save(a,"mug")
def nine():
    def box(name,s,fill,edge,hi,lo):
        a=new(s,s); rect(a,0,0,s-1,s-1,edge); rect(a,1,1,s-2,s-2,fill); rect(a,1,1,s-2,1,hi); rect(a,1,1,1,s-2,hi); rect(a,1,s-2,s-2,s-2,lo); rect(a,s-2,1,s-2,s-2,lo)
        for p in ((0,0),(0,s-1),(s-1,0),(s-1,s-1)): a[p][3]=0
        save(a,name)
    box("ui_button",12,(214,214,214),(28,28,30),(255,255,255),(140,140,140)); box("ui_panel",12,(255,255,255),(30,26,28),(255,255,255),(214,214,214))
    box("ui_inset",12,(26,30,30),(12,14,14),(16,18,18),(74,80,76))
    a=new(16,16); rect(a,0,0,15,15,(255,255,255)); a[2:14,2:14,3]=0; save(a,"ui_frame")
    # бумага с рваной кромкой
    w,h=100,190; a=noise_fill(w,h,(232,224,198),.035,.08); 
    for x in range(w): 
        if rng.random()<.35: a[0,x,3]=0
        if rng.random()<.35: a[h-1,x,3]=0
    a[:,0,:3]=(150,140,116); a[:,w-1,:3]=(150,140,116); a[h-2,:,:3]=(170,160,134); save(a,"paper")
    a=noise_fill(110,74,(196,206,196),.05,.06); 
    for y in range(74):
        for x in range(110):
            if (x+y+int(3*math.sin(x/5)))%9==0: a[y,x,:3]=(172,190,180)
    a[0]=a[-1]=(40,52,60,255); a[:,0]=a[:,-1]=(40,52,60,255); rect(a,1,1,108,11,(46,66,88)); save(a,"card")
    a=noise_fill(100,190,(222,206,164),.04,.06); a[:4]=(96,40,40,255); a[-3:]=(96,40,40,255); a[:,:3]=(96,40,40,255); a[:,-3:]=(96,40,40,255); a[:,3:5,:3]=(180,160,120); save(a,"book")
    w,h=480,270; yy,xx=np.mgrid[:h,:w]; dist=np.hypot((xx-240)/300,(yy-135)/170); al=np.clip((dist-.55)*.55,0,.6); a=np.zeros((h,w,4),np.uint8); a[...,3]=(np.floor(al*20+bayer(h,w))/20*255).clip(0,255); save(a,"vignette")
    a=new(64,64); k=m_ellipse(31.5,31.5,31,31,64,64)&~m_ellipse(31.5,31.5,28,28,64,64)|(m_ellipse(31.5,31.5,21,21,64,64)&~m_ellipse(31.5,31.5,19.5,19.5,64,64)); k&=rng.random((64,64))>.08; put(a,k,(255,255,255)); 
    im,d=L(64,64); d.polygon([(32,20),(36,29),(45,29),(38,35),(41,44),(32,38),(23,44),(26,35),(19,29),(28,29)],255); put(a,m(im)&(rng.random((64,64))>.1),(255,255,255)); save(a,"seal")

make_heads(); make_eyes(); make_noses(); make_mouths(); make_hair(); make_extras(); make_bodies(); make_furry(); make_closeups(); make_room(); make_desk(); make_title(); make_props(); nine()

# ---------------------------------------------------------------- сюжетные персонажи и ночные сцены
def make_story():
    # беретка и фотоаппарат Веры
    img=new(); im,d=L(); d.ellipse((28,8,90,34),255); d.ellipse((24,16,60,36),255); form(img,m(im),(150,44,52),r=5); im,d=L(); d.line((62,9,66,3),255,3); put(img,m(im),(96,26,34))
    im,d=L(); d.line((40,108,58,128),255,2); d.line((80,108,64,128),255,2); put(img,m(im),(36,32,36))
    im,d=L(); d.rounded_rectangle((46,122,76,139),2,255); d.rectangle((52,118,62,123),255); form(img,m(im),(74,78,84),r=3); put(img,m_ellipse(61,131,6,6),(24,26,32)); put(img,m_ellipse(61,131,3,3),(92,128,160)); put(img,m_ellipse(60,130,0,0),(240,240,240)); save(img,"acc_vera")
    # ушанка вахтёра
    img=new(); fz=rng.uniform(-.14,.14,(H,W)); im,d=L(); d.pieslice((30,4,90,58),180,360,255); form(img,m(im),(96,92,74),r=5)
    im,d=L(); d.rounded_rectangle((27,22,93,42),6,255); form(img,m(im),(124,104,82),r=4,extra=fz)
    for s in (-1,1): im,d=L(); d.rounded_rectangle((CX+s*34-6,24,CX+s*34+6,60),5,255); form(img,m(im),(124,104,82),r=4,extra=fz)
    put(img,m_ellipse(60,32,5,5),(196,160,60)); put(img,m_ellipse(60,32,3,3),(176,44,40)); save(img,"acc_ushanka")
    # ободок с ушами
    img=new()
    for s in (-1,1):
        im,d=L(); d.polygon([(CX+s*10,20),(CX+s*20,0),(CX+s*28,26)],255); form(img,m(im),(214,112,46),r=3); im,d=L(); d.polygon([(CX+s*15,20),(CX+s*20,7),(CX+s*24,23)],255); put(img,m(im),(240,206,190))
    save(img,"acc_ears")
    # халат Зины
    img=new(); im,d=L(); torso(d,45); form(img,m(im),(232,232,224),r=8)
    c,e=L(); e.polygon([(48,102),(72,102),(60,132)],255); form(img,m(c),(96,132,140),r=4)
    for s in (-1,1): c,e=L(); e.polygon([(CX+s*13,102),(CX+s*21,110),(CX,136),(CX+s*2,128)],255); form(img,m(c),(214,214,206),r=3)
    c,e=L(); e.rectangle((80,124,94,134),255); form(img,m(c),(216,216,208),r=2); ln(img,[(84,118),(84,128)],(170,50,50),2); ln(img,[(88,118),(88,128)],(50,80,150),2); save(img,"body_coat")
    # меховой костюм без головы
    img=new(); fz=rng.uniform(-.09,.09,(H,W)); im,d=L(); torso(d,48); d.ellipse((34,96,86,122),255); form(img,m(im),(214,112,46),r=8,extra=fz)
    form(img,m_ellipse(60,136,22,20)&(img[...,3]>0),(240,226,204),r=5,outline=.8,extra=fz); im,d=L(); d.ellipse((44,96,76,112),255); put(img,m(im),(70,36,24))
    for s in (-1,1):
        form(img,m_ellipse(CX+s*36,130,9,8),(214,112,46),r=4,extra=fz)
        for i in (-1,0,1): put(img,m_ellipse(CX+s*36+i*5,126,1,2),(238,150,160))
    save(img,"body_fursuit")
    # улыбка, которая не помещается на лице
    img=new(); a=m_ellipse(CX,80,20,9)&(np.mgrid[:H,:W][0]>=77); put(img,dilate(a),(120,44,48)); put(img,a,(36,12,20)); im,d=L()
    for x in range(41,80,4): d.rectangle((x,77,x+2,81),255); d.polygon([(x+1,90),(x+3,90),(x+2,84)],255)
    put(img,m(im)&a,(236,230,206)); save(img,"mouth_wide"); save(img,"mouth_wide_talk")
    # преподаватель-барсук
    make_furry({"prof":((104,98,100),(236,232,222),(44,38,42))})
    img=np.asarray(Image.open(os.path.join(OUT,"furry_prof.png")).convert("RGBA")).copy(); im,d=L()
    for s in (-1,1): d.polygon([(CX+s*20,30),(CX+s*11,36),(CX+s*7,60),(CX+s*20,66),(CX+s*28,56),(CX+s*27,38)],255)
    st=m(im); eye=m_ellipse(CX-16,54,10,10)|m_ellipse(CX+16,54,10,10); put(img,st&~eye,tint(light(st,4,.8),(54,48,52)))
    im,d=L(); d.ellipse((31,41,57,67),outline=255,width=2); d.ellipse((63,41,89,67),outline=255,width=2); d.line((57,52,63,52),255,2); d.line((31,52,24,48),255,2); d.line((89,52,96,48),255,2); put(img,m(im),(206,170,80))
    im,d=L(); d.line((36,37,50,33),255,4); d.line((84,37,70,33),255,4); put(img,m(im),(216,212,204))
    im,d=L(); d.rectangle((40,100,80,116),255); put(img,m(im),(74,92,82)); im,d=L(); d.polygon([(46,100),(60,110),(46,118)],255); d.polygon([(74,100),(60,110),(74,118)],255); form(img,m(im),(232,228,214),r=2)
    im,d=L(); d.polygon([(56,107),(64,107),(62,113),(67,139),(53,139),(58,113)],255); form(img,m(im),(150,44,48),r=3); save(img,"furry_prof")
    # прихожая ночью
    w,h=480,270; a=noise_fill(w,h,(86,74,62),.06,.35)
    for x in range(0,w,24): a[:214,x:x+9,:3]=(a[:214,x:x+9,:3]*.86).astype(np.uint8)
    a[214:]=noise_fill(w,h-214,(66,44,34),.08,.4); rect(a,0,210,w-1,215,(44,30,26))
    framed(a,164,22,316,232,(58,38,30),(26,18,18),(84,56,42)); framed(a,172,30,308,231,(96,62,42),(40,26,22),(130,88,58)); framed(a,186,44,294,116,(84,54,38),(48,30,24),(112,74,50)); framed(a,186,132,294,220,(84,54,38),(48,30,24),(112,74,50))
    im=Image.fromarray(a); d=ImageDraw.Draw(im); d.ellipse((234,76,246,88),fill=(180,150,80)); d.ellipse((237,79,243,85),fill=(16,14,18)); d.rectangle((292,122,302,128),fill=(200,168,84)); d.line((284,104,312,100),fill=(170,170,160),width=2)
    d.rectangle((52,70,112,74),fill=(52,34,28)); d.polygon([(66,74),(92,74),(100,178),(58,178)],fill=(46,52,58)); d.ellipse((62,58,98,74),fill=(38,34,36)); d.rectangle((54,70,106,73),fill=(38,34,36))
    d.rectangle((364,150,450,156),fill=(112,74,50)); d.rectangle((370,156,376,214),fill=(80,52,38)); d.rectangle((438,156,444,214),fill=(80,52,38)); d.polygon([(388,96),(422,96),(434,126),(376,126)],fill=(226,180,92)); d.rectangle((402,126,408,150),fill=(60,48,44))
    d.ellipse((58,218,82,228),fill=(24,20,22)); d.ellipse((84,218,108,228),fill=(24,20,22))
    a=np.asarray(im).copy(); yy,xx=np.mgrid[:h,:w]; k=np.clip(1.25-np.hypot((xx-405)/300,(yy-130)/220),.28,1.15); k=np.floor(k*12+bayer(h,w))/12; a[...,:3]=np.clip(a[...,:3]*k[...,None],0,255).astype(np.uint8); save(a,"bg_home")
    # подвал: настоящие студенты под лампами
    a=noise_fill(w,h,(44,52,50),.08,.2); a[110:]=noise_fill(w,h-110,(48,46,44),.1,-.1); rect(a,0,108,w-1,110,(22,26,26)); glow=np.zeros((h,w)); yy,xx=np.mgrid[:h,:w]
    for y,c in ((14,(74,82,78)),(26,(92,58,48))): rect(a,0,y,w-1,y+6,c); rect(a,0,y+1,w-1,y+1,tuple(int(v*1.4) for v in c))
    im=Image.fromarray(a); d=ImageDraw.Draw(im)
    for r,(by,sc,n) in enumerate(((128,.55,8),(166,.8,6),(222,1.2,4))):
        for i in range(n):
            x=int((i+.5)*w/n)+(r%2)*8; empty=(r==2 and i==2); q=lambda v:int(v*sc)
            d.line((x,33,x,by-q(62)),fill=(18,20,20)); d.polygon([(x-q(12),by-q(56)),(x+q(12),by-q(56)),(x+q(5),by-q(63)),(x-q(5),by-q(63))],fill=(66,86,76)); glow+=np.exp(-(((xx-x)/(24*sc))**2+((yy-by+q(18))/(34*sc))**2))
            if not empty:
                c=random.choice([(74,60,60),(58,68,84),(70,80,62),(88,78,60)]); d.polygon([(x-q(18),by),(x-q(15),by-q(20)),(x+q(15),by-q(20)),(x+q(18),by)],fill=c); d.ellipse((x-q(9),by-q(38),x+q(9),by-q(16)),fill=random.choice([(200,158,128),(170,122,94),(222,184,156)])); d.pieslice((x-q(10),by-q(41),x+q(10),by-q(17)),180,360,fill=random.choice([(44,34,32),(120,74,44),(72,58,50)]))
            d.rectangle((x-q(26),by,x+q(26),by+q(5)),fill=(122,84,54)); d.rectangle((x-q(24),by+q(5),x-q(21),by+q(30)),fill=(70,48,36)); d.rectangle((x+q(21),by+q(5),x+q(24),by+q(30)),fill=(70,48,36)); d.rectangle((x-q(8),by-q(2),x+q(8),by+q(1)),fill=(232,226,204))
            if empty: d.rectangle((x-q(15),by-q(14),x+q(15),by-q(3)),fill=(222,210,170)); d.line((x-q(11),by-q(9),x+q(11),by-q(9)),fill=(50,40,40),width=2)
    a=np.asarray(im).copy(); k=np.clip(.32+glow*.85,0,1.25); k=np.floor(k*10+bayer(h,w))/10; a[...,:3]=np.clip(a[...,:3]*k[...,None]*np.array([1.05,1,.8]),0,255).astype(np.uint8); save(a,"bg_basement")
make_story()

# ---------------------------------------------------------------- Гоша, таракан, самолётик
def make_more():
    # фото, нарисованное фломастером
    im=Image.new("RGBA",(80,100),(240,236,220,255)); d=ImageDraw.Draw(im); j=lambda v:v+random.randint(-1,1)
    d.ellipse((18,26,62,78),outline=(60,60,150),width=2); d.ellipse((20,28,61,76),outline=(80,80,170))
    for i in range(16): x=16+i*3; d.line((j(x),j(30),j(x+4),j(12+abs(i-8))),fill=(140,80,40),width=2)
    for x in (31,48): d.ellipse((x-4,42,x+4,50),outline=(30,30,40),width=1); d.point((x,46),fill=(30,30,40)); d.rectangle((x-1,45,x+1,47),fill=(30,30,40))
    d.line((40,50,37,58,42,58),fill=(200,90,60)); d.arc((28,54,52,70),15,165,fill=(210,50,50),width=2); d.line((40,78,40,99),fill=(60,60,150),width=2); d.line((14,96,40,84,66,96),fill=(60,60,150),width=2)
    for i in range(9): d.line((4,j(4+i*2),16-i,j(4+i)),fill=(236,190,50))
    im.save(os.path.join(OUT,"photo_crayon.png"))
    # фото кота
    c=Image.open(os.path.join(OUT,"cat.png")).convert("RGBA").crop((0,0,56,64)); im=Image.new("RGBA",(80,100),(158,176,186,255)); im.alpha_composite(c.resize((84,96),0),(0,14)); im.save(os.path.join(OUT,"photo_cat.png"))
    # таракан
    w,h=30,20; a=new(w,h); im,d=L(w,h)
    for x in (9,14,19): d.line((x,10,x-4,1),255,1); d.line((x,10,x-4,18),255,1)
    d.line((23,8,29,3),255,1); d.line((23,11,29,16),255,1); put(a,m(im),(58,30,20)); form(a,m_ellipse(13,10,9,4,w,h),(140,74,36),r=2); form(a,m_ellipse(22,10,3,3,w,h),(96,48,28),r=2); ln_=np.zeros((h,w),bool); ln_[10,5:20]=True; put(a,ln_,(70,36,22)); save(a,"roach")
    # бумажный самолётик
    w,h=40,24; a=new(w,h); im,d=L(w,h); d.polygon([(1,2),(39,12),(12,14)],255); put(a,m(im),(240,234,212)); im,d=L(w,h); d.polygon([(12,14),(39,12),(16,22)],255); put(a,m(im),(196,188,162)); im,d=L(w,h); d.line((1,2,39,12),255,1); d.line((12,14,39,12),255,1); d.line((1,2,12,14,16,22,39,12),255,1); put(a,m(im),(70,62,56)); im,d=L(w,h); d.line((12,8,22,11),255,1); put(a,m(im),(80,100,160)); save(a,"plane")
make_more()

# ---------------------------------------------------------------- яркие фурри
RAINBOW=[(255,70,90),(255,160,40),(255,232,70),(80,226,120),(60,180,255),(180,100,255)]
def recolor(img, mask, src, dst):
    """Меняет цвет шерсти, сохраняя светотень."""
    k=np.array(dst,float)/np.maximum(np.array(src,float),1); img[mask,:3]=np.clip(img[mask,:3]*k,0,255).astype(np.uint8)
def star(cx,cy,r):
    im,d=L(); d.polygon([(cx+math.sin(i*math.pi/5)*(r if i%2==0 else r*.45), cy-math.cos(i*math.pi/5)*(r if i%2==0 else r*.45)) for i in range(10)],255); return m(im)
def make_bright():
    K={ "fox": dict(c=(255,132,36),belly=(255,240,214),a=(255,64,140),b=(40,224,214),shirt=(64,72,214),s2=(255,220,60),eye=(40,190,110),dark=(92,30,70),ears="long"),
        "wolf":dict(c=(56,150,255),belly=(226,246,255),a=(120,255,236),b=(176,84,255),shirt=(255,84,124),s2=(255,236,240),eye=(255,196,40),dark=(34,34,96),ears="long"),
        "cat": dict(c=(190,92,255),belly=(255,224,246),a=(255,232,80),b=(255,96,190),shirt=(36,206,176),s2=(20,120,150),eye=(60,220,235),dark=(70,26,104),ears="short"),
        "bunny":dict(c=(116,236,168),belly=(255,250,236),a=(255,140,186),b=(80,170,255),shirt=(255,186,52),s2=(255,110,80),eye=(236,80,150),dark=(24,92,84),ears="bunny"),
        "dog": dict(c=(250,240,250),belly=(255,255,255),a=(255,120,170),b=(90,200,255),shirt=(44,40,84),s2=(255,255,255),eye=(90,120,255),dark=(70,50,110),ears="floppy")}
    yy,xx=np.mgrid[:H,:W]
    for n,k in K.items():
        img=new(); fz=rng.uniform(-.08,.08,(H,W)); c=k["c"]; F=lambda mask,col,r=5,o=.2: form(img,mask,col,r=r,base=.93,amp=1.3,outline=o,extra=fz)
        # хвост с полосами
        if n=="bunny": tail=m_ellipse(102,118,13,12); F(tail,k["belly"])
        else:
            im,d=L(); d.ellipse((86,64,116,128),255); d.ellipse((74,104,112,140),255); tail=m(im); F(tail,c)
            bands=RAINBOW if n=="dog" else [k["a"],c,k["b"],c,k["a"],k["b"]]
            for i,col in enumerate(bands): t=erode(tail)&(yy+((xx-100)//4)>=64+i*12)&(yy+((xx-100)//4)<64+(i+1)*12); recolor(img,t,c,col)
        # тело: пёстрая толстовка
        im,d=L(); d.rectangle((CX-17,84,CX+17,112),255); F(m(im),c)
        im,d=L(); torso(d,42,108); body=m(im); F(body,k["shirt"],7)
        for i,y in enumerate(range(114,140,7)): b=erode(body)&(yy>=y)&(yy<y+3); recolor(img,b,k["shirt"],RAINBOW[i%6] if n=="dog" else k["s2"])
        # уши
        for s in (-1,1):
            im,d=L(); e2,d2=L()
            if k["ears"]=="bunny": d.ellipse((CX+s*18-9,-4,CX+s*18+9,48),255); d2.ellipse((CX+s*18-4,4,CX+s*18+4,40),255)
            elif k["ears"]=="floppy": d.polygon([(CX+s*16,32),(CX+s*34,22),(CX+s*48,52),(CX+s*42,74),(CX+s*30,56)],255); d2.polygon([(CX+s*36,36),(CX+s*44,54),(CX+s*41,66),(CX+s*34,54)],255)
            else:
                t=0 if k["ears"]=="long" else 8; d.polygon([(CX+s*8,34),(CX+s*27,t),(CX+s*36,44)],255); d2.polygon([(CX+s*16,32),(CX+s*26,t+11),(CX+s*31,38)],255)
            em=m(im); F(em,c,4)
            if k["ears"]!="floppy": recolor(img,erode(em)&(yy<14 if k["ears"]!="short" else yy<18),c,k["b"])
            F(m(e2),k["a"] if n!="dog" else RAINBOW[4],3,.7)
        # голова и узор
        im,d=L()
        for s in (-1,1):
            for i in range(4): y=58+i*9; d.polygon([(CX+s*28,y-7),(CX+s*(45-i*3),y+5),(CX+s*24,y+8)],255)
        head=m_ellipse(CX,60,36,32)|m(im); F(head,c,8); inner=erode(head)
        if n=="fox":
            recolor(img,inner&(np.abs(xx-CX)>26+((yy%6)<3)*3),c,k["a"]); recolor(img,inner&(np.abs(xx-CX)<4)&(yy<50),c,k["b"])
        if n=="wolf":
            for s in (-1,1):
                im,d=L(); d.line([(CX+s*34,46),(CX+s*26,54),(CX+s*31,58),(CX+s*22,68)],255,4); d.line([(CX+s*6,30),(CX+s*11,38),(CX+s*5,41),(CX+s*10,48)],255,3); recolor(img,inner&m(im),c,k["a"])
            recolor(img,inner&(yy>76),c,k["b"])
        if n=="cat":
            for x,y,r in ((34,44,6),(86,48,6),(60,36,5),(30,66,4),(91,68,4)): recolor(img,inner&star(x,y,r),c,k["a"])
            recolor(img,inner&(xx+yy//6>100),c,k["b"])
        if n=="bunny":
            for x,y,r in ((36,42,5),(84,40,4),(60,34,4),(29,60,3),(92,60,4),(48,38,2),(74,34,2)): recolor(img,inner&m_ellipse(x,y,r,r),c,k["a"] if x%4 else k["b"])
        if n=="dog":
            for i,col in enumerate(RAINBOW): recolor(img,inner&(xx+((yy//5)%2)*2>=24+i*12)&(xx+((yy//5)%2)*2<24+(i+1)*12)&(yy<50),c,col)
        # морда
        F(m_ellipse(CX-20,75,16,14)|m_ellipse(CX+20,75,16,14)|m_ellipse(CX,82,18,13),k["belly"],6,.85); F(m_ellipse(CX,78,15,12),k["belly"],5,.8)
        for s in (-1,1):
            put(img,m_ellipse(CX+s*27,74,5,3)&((xx+yy)%2==0),(255,96,140))
            put(img,m_ellipse(CX+s*16,54,11,11),k["dark"]); put(img,m_ellipse(CX+s*16,54,9,9),(255,255,250)); put(img,m_ellipse(CX+s*15,55,7,8),k["eye"])
            put(img,m_ellipse(CX+s*15,58,5,4),tuple(min(255,v+60) for v in k["eye"])); put(img,m_ellipse(CX+s*15,55,3,5),(18,12,28))
            put(img,m_ellipse(CX+s*15-3,51,2,2),(255,255,255)); put(img,m_ellipse(CX+s*15+3,59,1,1),(255,255,255)); put(img,star(CX+s*15+3,52,2.5),(255,255,255))
            im,d=L(); d.line((CX+s*24,46,CX+s*29,42),255,2); put(img,m(im),k["dark"])
        put(img,m_ellipse(CX,70,6,4),k["a"] if n in("bunny","dog") else k["dark"]); put(img,m_ellipse(CX-2,69,1,0),(255,255,255))
        im,d=L(); d.arc((CX-13,68,CX,86),20,150,255,1); d.arc((CX,68,CX+13,86),30,160,255,1); d.line((CX,74,CX,79),255,1); put(img,m(im),k["dark"]); put(img,m_ellipse(CX+3,89,4,3),(255,90,120))
        # цветная чёлка
        for i,(x0,x1,tx,ty) in enumerate(((44,56,38,46),(50,64,52,49),(58,72,68,47),(66,78,80,42))):
            im,d=L(); d.polygon([(x0,27),(x1,24),(tx,ty)],255); F(m(im),RAINBOW[(i*2)%6] if n=="dog" else (k["a"],k["b"])[i%2],3)
        # лапки, ошейник, значок
        for s in (-1,1):
            F(m_ellipse(CX+s*24,128,11,10),c,4)
            for i in (-1,0,1): put(img,m_ellipse(CX+s*24+i*5,123,1,2),(255,120,170))
            put(img,m_ellipse(CX+s*24,130,5,3),(255,120,170))
        im,d=L(); d.rounded_rectangle((CX-18,100,CX+18,106),2,255); F(m(im),k["b"],2); F(star(CX,112,8),(255,220,60),3)
        # блёстки вокруг
        for x,y in ((8,30),(14,84),(110,20),(6,112),(113,56)):
            col=RAINBOW[(x+y)%6]
            for q in range(-2,3): put(img,(xx==x+q)&(yy==y)|(xx==x)&(yy==y+q),col)
            put(img,(xx==x)&(yy==y),(255,255,255))
        save(img,"furry_"+n)
    # костюм Лиса тех же цветов
    a=np.asarray(Image.open(os.path.join(OUT,"body_fursuit.png")).convert("RGBA")).copy(); orange=(a[...,3]>0)&(a[...,0].astype(int)-a[...,2]>60)&(a[...,1]>40)
    recolor(a,orange,(214,112,46),(255,132,36)); recolor(a,orange&(np.abs(xx-CX)>36)&(((yy+xx//3)%12)<5),(255,132,36),(255,64,140)); save(a,"body_fursuit")
make_bright()

# ---------------------------------------------------------------- коричнево-жёлтые разводы от тряпки
def make_smears():
    brown,ochre,mustard,light=(92,56,22),(142,94,30),(184,136,40),(222,184,78)
    for n in range(4):
        w,h=84,56; a=new(w,h); bend=random.uniform(-9,9); full=np.zeros((h,w),bool); strands=[]
        for k in range(13):
            y=11+k*2.6; edge=abs(k-6)/6; x0=random.uniform(4,10)+edge*12; x1=w-random.uniform(4,14)-edge*20
            pts=[(x0+(x1-x0)*t/14, y+bend*math.sin(math.pi*t/14)+random.uniform(-.5,.5)) for t in range(15)]
            im,d=L(w,h); d.line(pts,255,3 if k%4 else 2); k_=m(im); strands.append((k_,random.choice((brown,ochre,ochre,mustard,mustard,light)))); full|=k_
        # потёки вниз
        for i in range(3):
            x=random.randint(18,w-24); y=random.randint(26,36); im,d=L(w,h); d.line((x,y,x,y+random.randint(8,15)),255,2); q=m(im)|m_ellipse(x,min(h-4,y+14),1.6,2.2,w,h); strands.append((q,random.choice((brown,ochre)))); full|=q
        for k_,c in strands: put(a,k_,c)
        put(a,full&~erode(full)&(rng.random((h,w))<.6),brown)
        for i in range(9):
            t=random.uniform(0,6.28); put(a,m_ellipse(w/2+math.cos(t)*random.uniform(26,39),h/2+math.sin(t)*random.uniform(17,25),random.uniform(1,2.4),random.uniform(1,2),w,h),random.choice((brown,ochre,mustard)))
        gaps=(rng.random((h,w))<.05)&full; a[gaps,3]=0
        save(a,"smear%d"%n)
    w,h=10,10; a=new(w,h); put(a,m_ellipse(5,5,4,4,w,h),brown); put(a,m_ellipse(4.5,4.5,2.6,2.6,w,h),mustard); save(a,"drop")
    # сама тряпка в тех же пятнах
    a=np.asarray(Image.open(os.path.join(OUT,"rag.png")).convert("RGBA")).copy(); h,w=a.shape[:2]; on=erode(a[...,3]>0)
    for x,y,r,c in ((22,26,6,ochre),(24,25,3,mustard),(40,30,5,brown),(41,29,3,ochre),(38,10,4,mustard),(12,32,3,ochre)): put(a,m_ellipse(x,y,r,r*.7,w,h)&on,c)
    save(a,"rag")
make_smears()

# ---------------------------------------------------------------- лицо преподавателя на пульте (слои 54x54)
def make_me():
    w=h=54; cx=27; E=((cx-7,25),(cx+7,25)); lay=lambda: new(w,h)
    ell=lambda x,y,rx,ry: m_ellipse(x,y,rx,ry,w,h)
    def shp(f,): im,d=L(w,h); f(d); return m(im)
    grey,skin,dark,gold=(150,146,142),(222,176,142),(40,30,34),(206,168,72)
    # пиджак, воротник, галстук отдельно: кожа будет менять цвет
    a=lay(); form(a,shp(lambda d:d.polygon([(4,54),(7,46),(19,42),(35,42),(47,46),(50,54)],255)),(74,104,88),r=4)
    form(a,shp(lambda d:d.polygon([(20,41),(27,47),(22,52)],255)),(226,222,210),r=2); form(a,shp(lambda d:d.polygon([(34,41),(27,47),(32,52)],255)),(226,222,210),r=2)
    form(a,shp(lambda d:d.polygon([(25,46),(29,46),(31,54),(23,54)],255)),(158,46,50),r=2); save(a,"me_suit")
    a=lay(); form(a,shp(lambda d:d.rectangle((21,36,33,45),255)),skin,r=3,base=.62)
    for s_ in (-1,1): form(a,ell(cx+s_*15,27,3,4),skin,r=2,base=.75)
    face_=ell(cx,22,14,14)|ell(cx,30,12.5,12); form(a,face_,skin,r=6,base=.86)
    put(a,ell(cx,31,3,2),(204,140,112)); put(a,ell(cx-1,30,1,1),(240,200,170)); put(a,shp(lambda d:d.line((cx-3,33,cx+3,33),255,1)),(150,96,80)); save(a,"me_face")
    # причёски: зачёс, растрёпан, дыбом
    for n in range(3):
        a=lay(); k=ell(cx,15,15,8)&~ell(cx,25,11.5,11)
        if n==0: k|=shp(lambda d:d.polygon([(12,18),(16,8),(30,6),(41,12),(42,20),(36,13),(24,13),(15,19)],255))
        if n==1:
            for x,y,x2,y2 in ((13,14,8,8),(19,10,17,2),(26,9,29,1),(33,10,38,3),(39,14,46,10)): k|=shp(lambda d:d.line((x,y,x2,y2),255,4))
        if n==2:
            for i in range(9): t=math.pi*(1.06+i*.11); k|=shp(lambda d:d.polygon([(cx+math.cos(t-.24)*13,19+math.sin(t-.24)*10),(cx+math.cos(t+.24)*13,19+math.sin(t+.24)*10),(cx+math.cos(t)*(24+i%2*3),20+math.sin(t)*(18+i%2*3))],255))
        for s_ in (-1,1): k|=ell(cx+s_*14,22,1.6,4)
        form(a,k,grey,r=3,extra=rng.uniform(-.1,.1,(h,w))); save(a,"me_hair%d"%n)
    # белки, зрачки, веки
    for n,rx,ry in (("",4.4,3.6),("_wide",5,5)):
        a=lay(); 
        for x,y in E: put(a,ell(x,y,rx,ry),(238,236,226))
        save(a,"me_white"+n)
    for n,r in (("",1.8),("_small",.8)):
        a=lay()
        for x,y in E: put(a,ell(x,y,r,r),(38,54,48) if n=="" else (24,20,24))
        save(a,"me_pupil"+n)
    a=lay()
    for (x,y),s_ in zip(E,(-1,1)):
        for l in (((x+s_*5,y-2),(x+s_*2,y-1)),((x+s_*5,y+1),(x+s_*3,y)),((x-s_*4,y+1),(x-s_*2,y+2)),((x+s_*4,y+3),(x+s_*2,y+2))): put(a,shp(lambda d:d.line(l,255,1)),(206,66,60))
    save(a,"me_veins")
    lid,edge=(196,146,116),(92,56,48)
    for n,cut in (("half",-1),("low",1.2)):
        a=lay(); yy,xx=np.mgrid[:h,:w]
        for x,y in E: e=ell(x,y,5.2,4.6); put(a,e&(yy<=y+cut),lid); put(a,e&(yy>y+cut)&(yy<=y+cut+1),edge)
        save(a,"me_lid_"+n)
    a=lay()
    for x,y in E: put(a,ell(x,y,5.2,4.6),lid); put(a,shp(lambda d:d.arc((x-5,y-3,x+5,y+4),15,165,255,1)),edge)
    save(a,"me_lid_closed")
    a=lay()
    for x,y in E: put(a,ell(x,y,5.2,4.6),skin); put(a,shp(lambda d:d.arc((x-4,y-2,x+4,y+7),195,345,255,2)),edge)
    save(a,"me_lid_happy")
    # мешки под глазами
    for n in (1,2):
        a=lay()
        for x,y in E:
            put(a,shp(lambda d:d.arc((x-5,y-3,x+5,y+7),25,155,255,n)),(168,112,112) if n==1 else (126,82,104))
            if n==2: put(a,shp(lambda d:d.arc((x-5,y+1,x+5,y+9),40,140,255,1)),(160,108,112))
        save(a,"me_bags%d"%n)
    # очки
    for n,dy in (("",0),("_askew",2)):
        a=lay(); f=lambda d:[d.ellipse((E[0][0]-6,E[0][1]-6+dy,E[0][0]+6,E[0][1]+6+dy),outline=255),d.ellipse((E[1][0]-6,E[1][1]-6-dy//2,E[1][0]+6,E[1][1]+6-dy//2),outline=255),d.line((E[0][0]+6,25+dy//2,E[1][0]-6,25),255),d.line((E[0][0]-6,24+dy,12,23+dy),255),d.line((E[1][0]+6,24-dy//2,42,23-dy//2),255)]
        put(a,shp(f),gold); save(a,"me_glasses"+n)
    # брови: внутренний и внешний край
    for n,i,o,t in (("calm",17,17,2),("up",14,15,2),("worry",14,18,2),("angry",20,15,3),("droop",18,20,2)):
        a=lay()
        for (x,y),s_ in zip(E,(-1,1)): put(a,shp(lambda d:d.line((x-s_*4,i,x+s_*5,o),255,t)),(196,192,186)); 
        k=a[...,3]>0; b=dilate(k)&~k; put(a,b,(96,86,84)); save(a,"me_brow_"+n)
    # рты
    red,teeth=(120,48,50),(236,232,214); M=37
    a=lay(); put(a,shp(lambda d:d.arc((cx-7,M-6,cx+7,M+3),25,155,255,2)),red); save(a,"me_mouth_smile")
    a=lay(); put(a,shp(lambda d:d.line((cx-5,M,cx+5,M),255,2)),red); save(a,"me_mouth_flat")
    a=lay(); put(a,shp(lambda d:d.arc((cx-6,M-1,cx+6,M+7),205,335,255,2)),red); save(a,"me_mouth_frown")
    a=lay(); put(a,shp(lambda d:d.rounded_rectangle((cx-7,M-3,cx+7,M+3),2,255)),dark); put(a,shp(lambda d:d.rectangle((cx-6,M-2,cx+6,M+2),255)),teeth)
    put(a,shp(lambda d:[d.line((x,M-2,x,M+2),255) for x in range(cx-4,cx+6,3)]+[d.line((cx-6,M,cx+6,M),255)]),(120,104,96)); save(a,"me_mouth_grit")
    a=lay(); put(a,ell(cx,M+1,4,4),dark); put(a,ell(cx,M+3,3,1.4),(196,84,84)); save(a,"me_mouth_open")
    a=lay(); put(a,ell(cx,M+1,6,6.4),dark); put(a,ell(cx,M+5,4,2),(196,84,84)); put(a,shp(lambda d:d.rectangle((cx-3,M-4,cx+3,M-3),255)),teeth); save(a,"me_mouth_yawn")
    a=lay(); put(a,shp(lambda d:d.line([(cx-7,M+1),(cx-4,M-1),(cx,M+1),(cx+4,M-1),(cx+7,M+1)],255,2)),red); save(a,"me_mouth_wobble")
    # щетина, пот, грязь с тряпки, клок шерсти
    yy,xx=np.mgrid[:h,:w]
    for n,p_ in ((1,.22),(2,.5)):
        a=lay(); z=(ell(cx,33,12,9))&~ell(cx,29,9,6)&(yy>30)&(rng.random((h,w))<p_)&~ell(cx,M,5,1.5); put(a,z,(118,104,100)); save(a,"me_stubble%d"%n)
    a=lay(); put(a,ell(4,6,2.4,2.8)|shp(lambda d:d.polygon([(4,0),(2,5),(6,5)],255)),(70,140,190)); put(a,ell(3.6,6,1.2,1.4),(170,222,246)); save(a[:12,:10].copy(),"me_sweat")
    a=lay()
    for x,y,r in ((15,32,3),(18,35,2),(12,29,1.4),(38,15,2.4),(41,18,1.4),(35,40,1.8)): put(a,ell(x,y,r,r*.8),(104,64,24)); put(a,ell(x-.5,y-.5,r*.5,r*.4),(190,142,44))
    save(a,"me_dirt")
    a=lay()
    for i,c in enumerate(((255,96,170),(80,200,255),(255,210,70),(255,96,170),(80,200,255),(150,100,255))): t=i*1.1; put(a,shp(lambda d:d.arc((34+math.cos(t)*5,34+math.sin(t)*4,44+math.cos(t)*5,42+math.sin(t)*4),i*60,i*60+130,255,1)),c)
    save(a,"me_fur")
make_me()

# ---------------------------------------------------------------- крупный план слоями: серое красится в кожу, волосы и глаза студента
def make_close_layers():
    w,h=100,56; lay=lambda: new(w,h); ell=lambda x,y,rx,ry: m_ellipse(x,y,rx,ry,w,h); yy,xx=np.mgrid[:h,:w]
    def shp(f): im,d=L(w,h); f(d); return m(im)
    def g(v): return gray(np.full((h,w),v))
    skin=np.clip(.80+(bayer(h,w)-.5)*.07,0,1); dark=(30,22,28)
    # половина расстояния, полуоси, радиус радужки: те же пять форм, что на портрете
    spec=[(23,18,11,8),(23,18,11,8),(23,18,11,8),(29,14,10,7),(23,18,11,8)]
    for k,(dx,rx,ry,ir) in enumerate(spec):
        E=[50-dx,50+dx]; sc=[ell(x,29,rx,ry) for x in E]; allsc=sc[0]|sc[1]
        a=lay(); put(a,np.ones((h,w),bool),gray(skin))
        for x in E: put(a,ell(x,29,rx+3,ry+3),gray(skin*.82))
        nose=shp(lambda d:[d.line((45,34,42,56),255,1),d.line((55,34,58,56),255,1)]); put(a,nose,gray(skin*.78)); save(a,"ce_skin_%d"%k)
        for st in ("ok","red"):
            a=lay(); put(a,dilate(sc[0])|dilate(sc[1]),dark); put(a,allsc,(232,226,210))
            if st=="red":
                put(a,allsc&((xx+yy)%3==0),(240,196,184))
                for x in E:
                    im,d=L(w,h)
                    for _ in range(14): t=random.uniform(0,6.28); d.line((x+(rx-1)*math.cos(t),29+ry*math.sin(t),x+(ir+1)*math.cos(t+.2),29+(ir-1)*math.sin(t+.2)),255,1)
                    put(a,m(im)&allsc,(200,70,64))
            save(a,"ce_white_%d_%s"%(k,st))
        a=lay()
        for x in E: put(a,ell(x,29,ir,ir)&allsc,g(.62)); put(a,ell(x,29,ir-2,ir-2)&allsc,g(1.0))
        save(a,"ce_iris_%d"%k)
        for odd in (0,1):
            a=lay()
            for x in E:
                if odd:
                    for ox,oy in ((-3,-2),(3,-1),(0,4)): put(a,ell(x+ox,29+oy,1.6,1.6),(10,8,12))
                else: put(a,ell(x,29,3,3),(14,10,14))
                put(a,ell(x-3,25,1,1),(255,255,255))
            save(a,"ce_pupil_%d_%d"%(k,odd))
        # веки, мешки, ресницы
        if k==1:
            a=lay(); lid=(dilate(sc[0])|dilate(sc[1]))&(yy<24); put(a,lid,gray(skin*.7)); put(a,(dilate(sc[0])|dilate(sc[1]))&(yy==24),g(.2)); save(a,"ce_lid_1")
        if k==2:
            a=lay()
            for x in E:
                for o in (0,4): put(a,shp(lambda d:d.arc((x-15,28+o,x+15,46+o),35,145,255,2)),(120,84,98))
            save(a,"ce_bags_2")
        if k==4:
            a=lay()
            for x,s_ in zip(E,(-1,1)):
                for i in range(5): t=math.radians(-(20+i*16)); bx,by=x+s_*math.cos(t)*rx,29+math.sin(t)*ry; put(a,shp(lambda d:d.line((bx,by,bx+s_*(5-i*.5),by-5),255,2)),dark)
            save(a,"ce_lash_4")
    for k in range(3):
        a=lay()
        for x,s_ in ((27,-1),(73,1)):
            q=[((x-13,10),(x+13,10),4),((x-s_*13,14),(x+s_*13,6),6),((x-s_*13,4),(x+s_*13,12),4)][k]; put(a,shp(lambda d:d.line((q[0],q[1]),255,q[2])),g(.62))
        b=a[...,3]>0; put(a,b&(rng.random((h,w))<.3),g(.45)); save(a,"ce_brow_%d"%k)
    a=lay(); k=shp(lambda d:d.line((84,10,71,56),255,3)); put(a,dilate(k),(176,104,100)); put(a,shp(lambda d:d.line((84,10,71,56),255,1)),(120,52,56)); save(a,"ce_scar")
    a=lay()
    for _ in range(24): s_=random.choice((-1,1)); put(a,ell(50+s_*random.randint(12,42),random.randint(45,55),.8,.8),(164,98,72))
    save(a,"ce_freckles")
    for k,c in enumerate(((34,30,40),(66,40,30),(120,30,44))):
        a=lay(); im,d=L(w,h)
        for s_ in (-1,1):
            x=50+s_*25
            if k==0: d.ellipse((x-22,7,x+22,51),outline=255,width=3)
            if k==1: d.rectangle((x-22,12,x+22,47),outline=255,width=3)
            if k==2: d.polygon([(x-22,14),(x+22,14),(x+15,47),(x-15,47)],outline=255,width=3)
        d.line((46,26,54,26),255,3); put(a,m(im),c); save(a,"ce_glasses_%d"%k)
    # рот: губы, усы, щетина, бородка
    lips=ell(50,28,44,23)&~ell(50,28,40,19); inside=ell(50,28,44,23)
    a=lay(); put(a,np.ones((h,w),bool),gray(skin)); save(a,"ct_skin")
    a=lay(); l=np.where((yy<28),.86,1.0); put(a,lips,gray(l)); save(a,"ct_lips")
    st=rng.uniform(.5,.9,(h,w)); st=np.where((xx+yy//3)%3==0,.45,st)
    a=lay(); must=(~dilate(inside))&(yy<17); put(a,must,gray(st)); save(a,"ct_beard_0")
    a=lay(); put(a,~inside&((xx+yy)%2==0),g(.55)); save(a,"ct_beard_1")
    a=lay(); put(a,must|((~dilate(inside))&(yy>41)),gray(st)); save(a,"ct_beard_2")
    for n in ("ok","braces","odd"):
        q=np.asarray(Image.open(os.path.join(OUT,"close_teeth_%s.png"%n)).convert("RGBA")).copy(); q[~ell(50,28,40,19),3]=0; save(q,"ct_teeth_"+n)
    for n in ("close_eyes_ok","close_eyes_red","close_eyes_odd","close_teeth_ok","close_teeth_braces","close_teeth_odd"): os.remove(os.path.join(OUT,n+".png"))
make_close_layers()

# ---------------------------------------------------------------- папка, пометка ассистента, капитан полиции
def make_week():
    def dr(w,h,f): im,d=L(w,h); f(d); return m(im)
    # папка со стипендиями
    w,h=86,64; a=new(w,h)
    for k,(dx,dy) in enumerate(((6,1),(9,3),(4,4))): q=dr(w,h,lambda d:d.rectangle((dx+4,dy,dx+70,dy+50),fill=255)); put(a,dilate(q),(70,60,50)); put(a,q,(236-6*k,228-6*k,204))
    f=dr(w,h,lambda d:d.polygon([(2,12),(26,12),(31,17),(83,17),(83,61),(2,61)],255)); form(a,f,(232,128,132),r=5)
    put(a,dr(w,h,lambda d:d.rectangle((16,29,70,47),fill=255)),(240,232,206)); im,d=L(w,h); d.line((20,34,66,34),255,1); d.line((20,38,58,38),255,1); d.line((20,42,63,42),255,1); put(a,m(im),(70,50,60)); save(a,"folder")
    # пометка ассистента: кольцо от руки
    w,h=120,48; a=new(w,h); im,d=L(w,h); pts=[]
    for j in range(80): t=j/79*2.15*math.pi-.6; r=1-.035*j/79*2; pts.append((60+56*r*math.cos(t)+math.sin(t*3),24+20*r*math.sin(t)+math.cos(t*2)))
    d.line(pts,255,3); put(a,m(im),(255,255,255)); save(a,"mark_ring")
    # форма и фуражка капитана
    a=new(); im,d=L(); torso(d,50); form(a,m(im),(62,74,98),r=8)
    q=dr(W,H,lambda d:[d.polygon([(48,100),(60,112),(46,120)],255),d.polygon([(72,100),(60,112),(74,120)],255)]); form(a,q,(176,190,206),r=3)
    put(a,dr(W,H,lambda d:d.polygon([(57,110),(63,110),(65,139),(55,139)],255)),(28,32,42))
    for sx in (-1,1):
        q=dr(W,H,lambda d:d.polygon([(60+sx*24,110),(60+sx*44,117),(60+sx*46,122),(60+sx*25,115)],255)); put(a,q,(196,160,70))
        for k in range(4): put(a,m_ellipse(60+sx*(29+k*4),114+k*1.5,.8,.8),(250,240,200))
    put(a,m_ellipse(84,128,5,6),(212,176,84)); put(a,m_ellipse(84,128,3,4),(150,44,44)); save(a,"body_police")
    a=new(); form(a,dr(W,H,lambda d:d.polygon([(26,20),(40,8),(80,8),(94,20),(88,33),(32,33)],255)),(62,74,98),r=5)
    put(a,dr(W,H,lambda d:d.rectangle((32,30,88,36),fill=255)),(150,44,44)); form(a,dr(W,H,lambda d:d.polygon([(33,36),(87,36),(80,45),(60,48),(40,45)],255)),(34,36,46),r=3)
    put(a,m_ellipse(60,22,5,6),(212,176,84)); put(a,m_ellipse(60,22,2,3),(150,44,44)); save(a,"acc_cap")
def make_ceiling():
    """Продолжение аудитории вверх для экранов выше 16:9. Нижний край стыкуется с верхом room."""
    global rng; rng=np.random.default_rng(5); w,h=272,60; a=noise_fill(w,h,(158,152,122),.06,0)
    a[:30]=noise_fill(w,30,(112,112,100),.05,.2); rect(a,0,30,w-1,30,(60,58,50)); rect(a,0,31,w-1,33,(196,190,160)); rect(a,0,34,w-1,34,(98,92,74))
    for y in (8,20): rect(a,0,y,w-1,y,(92,92,82))
    for x in range(20,w,42): rect(a,x,0,x,29,(92,92,82))
    im=Image.fromarray(a); d=ImageDraw.Draw(im)
    for x in (52,168):   # лампы дневного света
        d.line((x+8,0,x+8,46),fill=(40,40,38)); d.line((x+44,0,x+44,46),fill=(40,40,38)); d.rectangle((x,46,x+52,49),fill=(74,80,76)); d.rectangle((x,46,x+52,46),fill=(120,128,120)); d.rectangle((x+2,50,x+50,52),fill=(250,246,214)); d.rectangle((x+2,53,x+50,53),fill=(214,206,164))
    d.rectangle((246,38,260,50),fill=(70,60,50)); d.rectangle((248,40,258,48),fill=(150,140,112)); [d.line((249,y,257,y),fill=(90,80,64)) for y in (42,44,46)]   # громкоговоритель
    save(np.asarray(im).copy(),"ceiling")
def make_egor():
    """Егор Креветкин: короткие тёмные волосы чёлкой набок, густые брови, щетина, клетчатая рубашка с расстёгнутым воротом."""
    global rng; rng=np.random.default_rng(12); yy,xx=np.mgrid[:H,:W]
    def dr(f): im,d=L(); f(d); return m(im)
    # волосы: шапка с чёлкой, виски короче и темнее
    f,d=L(); d.pieslice((32,18,88,78),180,360,255); d.rectangle((32,46,36,58),255); d.rectangle((84,46,88,58),255)
    cut(d,[(37,60),(37,48),(40,41),(50,39),(60,37),(70,36),(78,39),(82,45),(83,60)])
    for x,y in ((40,42),(46,41),(52,40),(58,39),(64,38),(70,38),(75,40)): d.polygon([(x-4,y-5),(x+4,y-6),(x-2,y+1)],255)
    for x,y in ((44,22),(51,19),(59,17),(67,18),(75,22)): d.polygon([(x-3,y+4),(x+1,y-1),(x+4,y+4)],255)
    a=m(f); img=new(); side=np.where(((xx<37)|(xx>83))&(yy>40),-.16,0)
    sweep=.10*np.sin((xx*.8+yy*1.5)*.75); form(img,a,r=5,base=.78,amp=1.8,extra=strands(a,.05)+side+sweep*(yy<44)); save(img,"hair_12"); save(new(),"hair_12_back")
    # глаза: спокойные, прикрытые сверху
    for closed in (False,True):
        img=new(); iris=new()
        for sx in (-1,1):
            x,y=CX+sx*11,58; sc=m_ellipse(x,y,6,3.4)&(yy>y-3)
            if closed: put(img,(yy==y+1)&(abs(xx-x)<6),(30,24,28)); continue
            put(img,dilate(sc),(92,58,52)); put(img,dilate(sc)&(yy<=y-3),(30,24,28)); put(img,sc,(228,224,212))
            put(iris,m_ellipse(x,y,3,3)&sc,(235,235,235)); put(iris,m_ellipse(x,y,1,1),(30,24,28)); put(iris,(yy==y-1)&(xx==x-1),(255,255,255))
        save(img,"eyes_5"+("_closed" if closed else "")); 
        if not closed: save(iris,"iris_5")
    # густые прямые брови
    img=new()
    for sx in (-1,1): put(img,dr(lambda d:d.polygon([(CX+sx*5,49),(CX+sx*6,52),(CX+sx*14,50),(CX+sx*19,53),(CX+sx*17,48),(CX+sx*12,46)],255)),gray(np.full((H,W),.62)))
    save(img,"brows_3")
    # щетина: редкие точки над губой и по подбородку
    img=new(); chin=face(0)&~dilate(~face(0))&(yy>78)&~m_ellipse(CX,84,11,5); edge=np.clip((yy-80)/16.,0,1)
    dots=chin&(((xx+yy)%2)==0)&(rng.random((H,W))<.25+.65*edge); lip=m_ellipse(CX,79,11,2)&(((xx+yy)%2)==0)
    put(img,dots|lip,gray(np.full((H,W),1.0))); save(img,"beard_3")
    # рот с полными губами
    for talk in (False,True):
        img=new(); y=85
        if talk: put(img,m_ellipse(CX,y,8,4),(188,112,104)); put(img,m_ellipse(CX,y,6,2.4),(48,20,28)); put(img,(yy==y-2)&(abs(xx-CX)<5),(222,214,190))
        else:
            put(img,dr(lambda d:d.polygon([(51,y),(56,y-2),(60,y-1),(64,y-2),(69,y)],255)),(186,108,102)); put(img,m_ellipse(CX,y+1,7,2)&(yy>y),(206,128,118)); put(img,(yy==y)&(abs(xx-CX)<10),(104,52,54))
        save(img,"mouth_egor"+("_talk" if talk else ""))
    # клетчатая рубашка: мелкая сине-белая клетка, ворот с тёмной изнанкой, пуговицы
    img=new(); im,d=L(); torso(d,48); a=m(im); l=light(a,8,.86,1.3); u,v=(xx+2)//2%2,yy//2%2
    col=np.where((u+v)[...,None]==0,(226,230,228),np.where((u+v)[...,None]==1,(126,146,158),(48,70,92))); l=np.where(a&~erode(a),.2,l); put(img,a,np.clip(col*l[...,None],0,255).astype(np.uint8))
    q=dr(lambda d:d.polygon([(49,103),(71,103),(61,125),(59,125)],255)); put(img,q,tint(light(q,4,.68,1.3),(246,208,176)))
    for sx in (-1,1):
        q=dr(lambda d:d.polygon([(CX+sx*11,101),(CX+sx*15,104),(CX+sx*4,126),(CX+sx*1,125)],255)); put(img,q,(78,88,116))
        q=dr(lambda d:d.polygon([(CX+sx*13,99),(CX+sx*19,105),(CX+sx*21,120),(CX+sx*7,122)],255)); put(img,q,np.clip(col*np.where(q&~erode(q),.35,1.0)[...,None],0,255).astype(np.uint8))
    put(img,(xx==60)&(yy>125)&a,(38,52,70)); put(img,(xx==56)&(yy>125)&a,(84,104,122))
    for y in (130,137): put(img,m_ellipse(58,y,1,1),(96,66,46))
    save(img,"body_egor")
def make_library():
    """Читательский билет: та же корочка, но бордовая шапка, жёлтая бумага в линейку и книжка в углу."""
    global rng; rng=np.random.default_rng(7); a=noise_fill(110,74,(236,206,142),.05,.08)
    for y in range(17,72,6): a[y,2:108,:3]=(220,184,116)
    a[0]=a[-1]=(84,30,26,255); a[:,0]=a[:,-1]=(84,30,26,255); rect(a,1,1,108,11,(142,44,38)); rect(a,1,12,108,12,(206,150,70))
    rect(a,95,3,99,9,(240,226,190)); rect(a,101,3,105,9,(240,226,190)); rect(a,100,4,100,10,(84,30,26))
    for x in (96,102): rect(a,x,5,x+2,5,(150,120,90)); rect(a,x,7,x+2,7,(150,120,90))
    save(a,"card_library")
make_ceiling()
make_week()
make_egor()
make_library()

_f = Image.open(os.path.join(OUT, 'furry_fox.png')).crop((16, 0, 106, 90)); _i = Image.new('RGBA', (96, 96), (62, 86, 72, 255)); _i.alpha_composite(_f, (4, 6)); _i.resize((256, 256), 0).resize((256, 256)).save(os.path.join(OUT, '..', '..', 'Icon.png'))

# ---------------------------------------------------------------- контрольный лист: python make_art.py sheet.png
import sys
if len(sys.argv) > 1:
    def load(n): return Image.open(os.path.join(OUT, n+".png")).convert("RGBA")
    def tn(im,c): a=np.asarray(im).astype(float); a[...,:3]*=np.array(c)/255; return Image.fromarray(a.astype(np.uint8),"RGBA")
    sheet = Image.new("RGBA",(W*8,H*3),(110,116,98,255)); r=random.Random(5)
    skins=[(244,204,170),(226,178,142),(198,146,110),(150,104,78)]; hc=[(70,48,38),(34,30,36),(190,146,84),(150,70,40),(120,120,126),(74,120,140)]
    for i in range(24):
        x,y=(i%8)*W,(i//8)*H
        if i>=21: sheet.alpha_composite(load("furry_"+["fox","wolf","cat"][i-21]),(x,y)); continue
        s=r.choice(skins); c=r.choice(hc); hr=i%12; ey=i%5; cl=r.choice([(120,60,60),(70,90,120),(90,110,80),(150,130,90)])
        for im in [tn(load(f"hair_{hr}_back"),c),tn(load(f"body_{i%6}"),cl),tn(load(f"head_{i%4}"),s),load(f"mouth_{r.randrange(5)}"),load(f"eyes_{ey}"),tn(load(f"iris_{ey}"),(110,150,130)),tn(load(f"nose_{r.randrange(5)}"),s),tn(load(f"brows_{i%3}"),c)]+([load(f"mark_{i%5}")] if i%2 else [])+([tn(load(f"beard_{i%3}"),c)] if hr<7 and i%3==1 else [])+[tn(load(f"hair_{hr}"),c)]+([load(f"glasses_{i%3}")] if i%4==0 else [])+([load("earpiece")] if i==5 else []): sheet.alpha_composite(im,(x,y))
    sheet=sheet.resize((W*16,H*6),0); sheet.save(sys.argv[1])
    b=Image.new("RGBA",(1500,1000),(60,60,60,255))
    b.paste(load("room").resize((816,480),0),(0,0)); b.paste(load("title").resize((660,371),0),(830,0)); x=0
    for n in ["ct_teeth_ok","ct_teeth_braces","ct_teeth_odd"]: b.paste(load(n).resize((200,112),0),(x,490)); x+=210
    x=0
    for n in ["close_hands_ok","close_hands_ink","close_hands_cheat","close_hands_odd"]: b.paste(load(n).resize((200,112),0),(x,610)); x+=210
    x=0
    for n in ["rag","phone","cat","fuse","fur","splat","mug","seal"]: 
        i=load(n); i=i.resize((i.width*3,i.height*3),0); b.alpha_composite(i,(x,740)); x+=i.width+10
    x=0
    base=[("hair_8_back",(170,80,50)),("body_3",(94,114,82)),("head_3",(246,208,176)),("mouth_3",(255,)*3),("eyes_4",(255,)*3),("iris_4",(104,148,104)),("nose_3",(246,208,176)),("brows_0",(170,80,50)),("hair_8",(170,80,50)),("acc_vera",(255,)*3)]
    dean=[("body_5",(72,72,84)),("head_1",(246,208,176)),("mouth_wide",(255,)*3),("eyes_0",(255,)*3),("iris_0",(120,124,132)),("nose_2",(246,208,176)),("brows_1",(132,132,138)),("hair_1",(132,132,138))]
    fox=[("body_fursuit",(255,)*3),("head_0",(246,208,176)),("mouth_1",(255,)*3),("eyes_2",(255,)*3),("iris_2",(140,96,60)),("nose_4",(246,208,176)),("hair_11",(200,110,60)),("acc_ears",(255,)*3)]
    sem=[("body_0",(72,72,84)),("head_2",(230,184,148)),("mouth_0",(255,)*3),("beard_0",(170,170,170)),("eyes_2",(255,)*3),("nose_1",(230,184,148)),("acc_ushanka",(255,)*3)]
    st=Image.new("RGBA",(W*5,H),(110,116,98,255))
    for i,c in enumerate((base,dean,fox,sem)):
        for n,t in c: st.alpha_composite(tn(load(n),t),(i*W,0))
    st.alpha_composite(load("furry_prof"),(4*W,0)); o=Image.new("RGBA",(1440,1110)); o.paste(st.resize((1440,672),0) if 0 else st.resize((1200,280),0),(0,0)); o.paste(load("bg_home").resize((720,405),0),(0,300)); o.paste(load("bg_basement").resize((720,405),0),(720,300)); o.crop((0,0,1440,705)).save(sys.argv[1].replace(".png","_c.png"))
    b.paste(load("desk").resize((208,270),0),(860,610)); b.paste(load("card").resize((220,148),0),(1080,610)); b.save(sys.argv[1].replace(".png","_b.png"))
def make_quiet():
    """Лупа, руки на столе, маски карантина и вещи, которые в аудитории оказываются не такими."""
    global rng; rng=np.random.default_rng(21); yy,xx=np.mgrid[:H,:W]
    def dr(w,h,f): im,d=L(w,h); f(d); return m(im)
    # лупа: стекло 68 точек, латунный обод, деревянная ручка вправо вниз
    w=h=116; a=new(w,h); ring=m_ellipse(38,38,38,38,w,h)&~m_ellipse(38,38,34,34,w,h)
    grip=dr(w,h,lambda d:d.line((70,70,106,106),255,13)); form(a,grip|m_ellipse(107,107,6,6,w,h),(120,72,44),r=4,base=.72)
    form(a,dr(w,h,lambda d:d.line((63,63,72,72),255,11)),(206,168,84),r=3); form(a,ring,(206,168,84),r=3,base=.82)
    g=dr(w,h,lambda d:d.arc((10,10,66,66),195,245,255,2))|dr(w,h,lambda d:d.arc((10,10,66,66),255,265,255,2)); put(a,g,(255,255,255)); a[g,3]=120; save(a,"lens")
    a=new(68,68); put(a,m_ellipse(34,34,34,34,68,68),(255,255,255)); save(a,"lens_hole")
    # сложенные руки: кисти красятся в кожу, рукава в одежду
    w,h=56,20; a=new(w,h); fist=m_ellipse(21,11,10,7,w,h)|m_ellipse(35,11,10,7,w,h); l=light(fist,4,.86,1.3); l=np.where(fist&~erode(fist),.3,l); put(a,fist,gray(l))
    for x in (24,28,32,36): put(a,dr(w,h,lambda d:d.line((x,7,x-3,14),255,1)),gray(np.full((h,w),.55)))
    put(a,dr(w,h,lambda d:d.line((22,6,33,4),255,2)),gray(np.full((h,w),.92))); save(a,"hands_rest")
    a=new(w,h); sl=dr(w,h,lambda d:[d.polygon([(0,6),(11,4),(14,16),(0,19)],255),d.polygon([(55,6),(44,4),(41,16),(55,19)],255)]); l=light(sl,4,.86,1.3); l=np.where(sl&~erode(sl),.28,l); put(a,sl,gray(l)); save(a,"hands_cuffs")
    # маски: медицинская, чёрная, самодельная в горошек; каждая на лице и спущенная на подбородок
    up=dr(W,H,lambda d:d.polygon([(38,74),(48,71),(60,68),(72,71),(82,74),(81,88),(73,98),(60,101),(47,98),(39,88)],255))
    down=dr(W,H,lambda d:d.polygon([(41,95),(50,98),(60,99),(70,98),(79,95),(77,104),(69,109),(60,110),(51,109),(43,104)],255))
    for k,c in enumerate(((138,186,206),(52,52,62),(222,208,186))):
        for name,q in (("",up),("_down",down)):
            a=new(); y0=74 if not name else 95
            for sx in (-1,1):
                put(a,dr(W,H,lambda d:d.line((CX+sx*21,y0+2,CX+sx*28,62),255,1)),tuple(int(v*.8) for v in c))
                if not name: put(a,dr(W,H,lambda d:d.line((CX+sx*20,y0+13,CX+sx*28,68),255,1)),tuple(int(v*.7) for v in c))
            form(a,q,c,r=6,base=.86)
            if k==0:
                for y in ((80,86,92) if not name else (101,105)): put(a,(yy==y)&erode(q),(104,150,172)); put(a,(yy==y+1)&erode(q),(166,206,220))
                if not name: put(a,(yy==71)&(abs(xx-CX)<8)&q,(232,240,242))
            if k==1 and not name: put(a,(xx==CX)&erode(q),(36,36,44)); put(a,(xx==CX+1)&erode(q),(76,76,88))
            if k==2:
                for y in range(72,112,7):
                    for x in range(40+(y//7%2)*4,84,8): put(a,m_ellipse(x,y,1.4,1.4)&erode(q),(188,70,72))
            save(a,"mask_%d%s"%(k,name))
    # маска преподавателя
    w=h=54; a=new(w,h); q=dr(w,h,lambda d:d.polygon([(15,31),(21,30),(27,28),(33,30),(39,31),(38,38),(34,43),(27,45),(20,43),(16,38)],255))
    for sx in (-1,1): put(a,dr(w,h,lambda d:d.line((27+sx*11,32,27+sx*15,26),255,1)),(110,150,168))
    form(a,q,(138,186,206),r=4,base=.86); y2,_=np.mgrid[:h,:w]
    for y in (34,38): put(a,(y2==y)&erode(q),(104,150,172))
    save(a,"me_mask")
    # портрет, из которого вышли
    w,h=9,19; a=new(w,h); rect(a,0,0,8,18,(120,84,40)); rect(a,2,2,6,16,(120,112,100)); rect(a,2,14,6,16,(92,84,76)); rect(a,3,13,3,13,(64,58,54)); save(a,"q_portrait")
    # приоткрытая дверь: щель и сдвинутое полотно
    w,h=17,124; a=new(w,h); rect(a,0,0,16,123,(8,8,12)); rect(a,0,0,5,123,(92,62,42)); rect(a,5,0,5,123,(38,26,22)); rect(a,0,0,5,0,(126,88,58)); rect(a,16,0,16,123,(38,26,22)); rect(a,1,54,4,57,(206,176,92))
    for y in range(4,120): 
        if y%2: a[y,6,:3]=(20,20,28)
    save(a,"q_door")
make_quiet()

# ---------------------------------------------------------------- линии: пальто на стуле и Митин рисунок
def make_lines():
    global rng; rng=np.random.default_rng(62); w,h=46,64; a=new(w,h); yy,xx=np.mgrid[:h,:w]
    def dr(f,w=w,h=h): im,d=L(w,h); f(d); return m(im)
    wood=dr(lambda d:[d.rectangle((9,3,37,6),fill=255),d.rectangle((9,3,11,63),fill=255),d.rectangle((35,3,37,63),fill=255),d.rectangle((8,44,38,47),fill=255)]); form(a,wood,(120,78,48),r=2)
    body=dr(lambda d:d.polygon([(11,6),(19,2),(27,2),(35,6),(41,14),(42,50),(36,56),(10,56),(4,50),(5,14)],255)); form(a,body,(52,54,64),r=5,base=.8)
    for x in (10,36): put(a,(xx==x)&(yy>16)&(yy<50)&body,(30,30,38))
    form(a,dr(lambda d:d.polygon([(17,2),(23,14),(13,18),(12,6)],255)),(66,68,80),r=2); form(a,dr(lambda d:d.polygon([(29,2),(23,14),(33,18),(34,6)],255)),(66,68,80),r=2)
    put(a,(xx==23)&(yy>14)&(yy<56),(26,26,32))
    for y in (22,32,42): put(a,m_ellipse(26,y,1,1,w,h),(120,112,96))
    form(a,m_ellipse(27,25,3,3,w,h),(208,190,120),r=1); put(a,(yy==25)&(abs(xx-27)<2),(80,60,40))
    snow=body&(yy<9)&(rng.random((h,w))<.45); put(a,snow,(226,232,240)); save(a,"coat")
    # листок в клетку: маска и два зелёных глаза
    w,h=80,64; a=new(w,h); yy,xx=np.mgrid[:h,:w]; page=dr(lambda d:d.polygon([(1,3),(77,1),(79,61),(3,63)],255),w,h); put(a,page,(238,234,216)); put(a,page&((xx%6==0)|(yy%6==0)),(200,212,220)); put(a,page&~erode(page),(150,140,120)); g=(74,74,82)
    ln=lambda f:dr(f,w,h)
    put(a,ln(lambda d:d.polygon([(22,34),(40,30),(58,34),(56,48),(40,55),(24,48)],255)),(214,226,230)); put(a,ln(lambda d:d.line([(22,34),(40,30),(58,34),(56,48),(40,55),(24,48),(22,34)],255,1)),g)
    for y in (38,43,48): put(a,ln(lambda d:d.line((27,y,53,y),255,1)),(150,164,172))
    put(a,ln(lambda d:[d.line((22,35,14,27),255,1),d.line((58,35,66,27),255,1)]),g)
    for cx in (30,50):
        put(a,ln(lambda d:d.ellipse((cx-7,16,cx+7,26),outline=255)),g); put(a,m_ellipse(cx,21,3.4,3.4,w,h),(70,160,90)); put(a,m_ellipse(cx,21,1,1,w,h),(24,40,30)); put(a,ln(lambda d:[d.line((cx-5,16,cx-7,13),255,1),d.line((cx,15,cx,12),255,1),d.line((cx+5,16,cx+7,13),255,1)]),g)
    put(a,ln(lambda d:[d.line((24,8,34,7),255,1),d.line((46,7,56,8),255,1)]),g); save(a,"eyes_drawing")
make_lines()

# ---------------------------------------------------------------- расходники на кафедре и пятно перед глазами
def make_items():
    global rng; rng=np.random.default_rng(77); w,h=18,22
    def dr(f): im,d=L(w,h); f(d); return m(im)
    # термос с чаем
    a=new(w,h); form(a,dr(lambda d:d.rounded_rectangle((4,6,13,21),2,255)),(58,120,112),r=3); form(a,dr(lambda d:d.rounded_rectangle((5,1,12,6),1,255)),(206,200,184),r=2)
    put(a,dr(lambda d:d.rectangle((4,11,13,13),fill=255)),(222,186,96)); put(a,dr(lambda d:d.line((4,9,13,9),255,1)),(36,78,74)); save(a,"item_tea")
    # плитка шоколада
    a=new(w,h); form(a,dr(lambda d:d.rectangle((3,2,14,14),fill=255)),(104,62,40),r=2)
    for x in (6,10): put(a,dr(lambda d,x=x:d.line((x,3,x,13),255,1)),(70,40,28))
    for y in (6,10): put(a,dr(lambda d,y=y:d.line((4,y,13,y),255,1)),(70,40,28))
    form(a,dr(lambda d:d.polygon([(2,12),(5,10),(8,12),(11,10),(15,12),(15,21),(2,21)],255)),(176,52,58),r=2); put(a,dr(lambda d:d.rectangle((4,15,13,18),fill=255)),(236,220,176)); save(a,"item_choco")
    # пузырёк валерьянки
    a=new(w,h); form(a,dr(lambda d:d.rounded_rectangle((3,8,14,21),3,255)),(134,78,38),r=3); form(a,dr(lambda d:d.rectangle((6,4,11,8),fill=255)),(134,78,38),r=1); form(a,dr(lambda d:d.rectangle((5,1,12,4),fill=255)),(232,230,220),r=1)
    put(a,dr(lambda d:d.rectangle((4,12,13,18),fill=255)),(238,232,208)); put(a,dr(lambda d:[d.line((6,14,11,14),255,1),d.line((6,16,10,16),255,1)]),(70,110,70)); save(a,"item_drops")
    # беруши в коробочке
    a=new(w,h); form(a,dr(lambda d:d.rounded_rectangle((1,11,16,21),2,255)),(92,116,150),r=2); put(a,dr(lambda d:d.line((2,14,15,14),255,1)),(60,78,106))
    for x in (4,10): form(a,dr(lambda d,x=x:d.rounded_rectangle((x,4,x+4,13),2,255)),(240,150,70),r=2)
    form(a,dr(lambda d:d.rounded_rectangle((1,13,16,21),2,255)),(110,136,172),r=2); save(a,"item_plugs")
    # пятно: рваный край через шахматный растр, чтобы было видно сквозь него
    w,h=64,64; a=new(w,h); yy,xx=np.mgrid[:h,:w]; t=np.arctan2(yy-32,xx-32); q=np.hypot(xx-32,yy-32); edge=24+3*np.sin(t*3+1)+2*np.sin(t*5+2)
    k=(q<edge-9)|((q<edge-4)&((xx+yy)%2==0))|((q<edge)&(xx%2==0)&(yy%2==0)); put(a,k,(16,14,22)); save(a,"blot")
make_items()

# ---------------------------------------------------------------- гости: Любомир Теодорович, Белых, корзина и запах из сумки
def make_guests():
    def dr(f,w=W,h=H): im,d=L(w,h); f(d); return m(im)
    def art(n): return np.asarray(Image.open(os.path.join(OUT,n+".png")).convert("RGBA"))
    # дед: лысина, седые пряди над ушами
    f,d=L()
    for s in (-1,1):
        for x,y,r in ((31,44,6),(30,52,6),(33,37,5),(31,59,5)): d.ellipse((CX+s*x-r,y-r,CX+s*x+r,y+r),255)
    cut(d,[(37,70),(37,34),(83,34),(83,70)]); hair("13",f)
    # морщины, мешки под глазами, складки у рта
    a=new(); dark=(170,122,96)
    for y,x0,x1 in ((33,47,73),(37,45,75),(41,49,71)): put(a,dr(lambda d:d.arc((x0,y-2,x1,y+4),200,340,255,1)),dark)
    for s in (-1,1):
        put(a,dr(lambda d:d.line((CX+s*7,76,CX+s*13,85),255,1)),dark); put(a,dr(lambda d:d.line((CX+s*20,62,CX+s*24,59),255,1)),dark); put(a,dr(lambda d:d.line((CX+s*20,65,CX+s*24,66),255,1)),dark)
    save(a,"acc_ded")
    # кардиган, из карманов торчат буклеты, в руках веер брошюр
    a=new(); form(a,dr(lambda d:torso(d,45)),(142,116,82),r=8)
    form(a,dr(lambda d:d.polygon([(48,100),(72,100),(60,136)],255)),(222,216,196),r=3); put(a,dr(lambda d:d.line((60,106,60,139),255,2)),(84,64,44))
    for y in (118,128): put(a,m_ellipse(64,y,1.4,1.4),(226,196,110))
    for x,y,c in ((22,112,(214,84,74)),(27,110,(88,150,190)),(32,113,(236,200,92))): q=dr(lambda d:d.polygon([(x,y),(x+7,y-2),(x+9,y+14),(x+2,y+16)],255)); put(a,q,(40,30,30)); put(a,erode(q),c)
    q=dr(lambda d:d.rectangle((19,124,43,137),255)); form(a,q,(124,100,70),r=3)
    for k,c in enumerate(((236,200,92),(120,176,110),(214,84,74),(236,230,210),(88,150,190))):
        t=math.radians(-125+k*26); bx,by=88,139; ux,uy=math.cos(t),math.sin(t); vx,vy=-uy,ux
        q=dr(lambda d:d.polygon([(bx-vx*5,by-vy*5),(bx+vx*5,by+vy*5),(bx+ux*27+vx*6,by+uy*27+vy*6),(bx+ux*27-vx*6,by+uy*27-vy*6)],255)); put(a,q,(40,30,30)); put(a,erode(q),c)
    save(a,"body_lubomir")
    # Белых: плотный, жилетка поверх рубашки, галстук
    a=new(); form(a,dr(lambda d:d.polygon([(44,102),(76,102),(104,108),(114,118),(119,139),(1,139),(6,118),(16,108)],255)),(178,192,204),r=9)
    v=dr(lambda d:[d.polygon([(40,105),(52,104),(60,122),(68,104),(80,105),(94,139),(26,139)],255),d.ellipse((24,118,96,170),255)]); form(a,v,(104,58,64),r=9)
    put(a,v&(((np.indices((H,W))[1]+np.indices((H,W))[0])%8)==0)&erode(v),(132,78,80))
    form(a,dr(lambda d:[d.polygon([(48,99),(60,111),(45,117)],255),d.polygon([(72,99),(60,111),(75,117)],255)]),(214,222,230),r=3); form(a,dr(lambda d:d.polygon([(56,109),(64,109),(62,114),(64,124),(60,127),(56,124),(58,114)],255)),(58,78,120),r=2)
    for y in (128,135): put(a,m_ellipse(60,y,1.5,1.5),(214,180,110))
    save(a,"body_belykh")
    # проседь поверх тёмных волос, второй подбородок, румянец
    a=new(); h=art("hair_0"); k=h[...,3]>0; yy,xx=np.indices((H,W)); inner=erode(k); side=np.clip((np.abs(xx-CX)-12)/18,0,1)
    grey=inner&(rng.random((H,W))<.12+.62*side)&((xx%2==0)|(side>.7)); put(a,grey,(168,168,172))
    put(a,dr(lambda d:d.arc((44,82,76,97),25,155,255,1)),(186,124,98))
    for s in (-1,1): put(a,m_ellipse(CX+s*18,72,5,3)&((xx+yy)%2==0),(226,140,120))
    save(a,"acc_belykh")
    # мусорная корзина из проволоки
    w,h=72,76; a=new(w,h); body=dr(lambda d:d.polygon([(5,12),(66,12),(58,73),(13,73)],255),w,h); yy,xx=np.indices((h,w)); put(a,body,(44,48,50))
    net=body&(((xx+yy)%8<2)|((xx-yy)%8<2)); put(a,net,(130,140,142)); put(a,dr(lambda d:d.rectangle((13,70,58,74),255),w,h),(104,112,114))
    put(a,dr(lambda d:d.ellipse((2,3,69,20),255),w,h),(176,186,188)); put(a,dr(lambda d:d.ellipse((6,6,65,17),255),w,h),(26,28,30)); save(a,"bin")
    # запах: зелёная змейка
    w,h=16,44; a=new(w,h); im,d=L(w,h); d.line([(8+4.5*math.sin(y/6.0),y) for y in range(2,42)],255,3); put(a,m(im),(150,170,70)); im,d=L(w,h); d.line([(7+4.5*math.sin(y/6.0),y) for y in range(4,40)],255,1); put(a,m(im),(200,214,112)); save(a,"stink")
make_guests()
