"""Offline layout demonstration from actual C# model, using Pillow font approximations.
Not an in-game screenshot or an ImGui render; no user PC or external assets."""
import json,sys
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
root=Path(__file__).resolve().parents[2]
out=Path(sys.argv[2]);out.mkdir(exist_ok=True,parents=True)
models=json.loads(Path(sys.argv[1]).read_text())
fonts='/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc'
def ff(n):return ImageFont.truetype(fonts,max(1,round(n)),index=3)
def rgb(v):return ((v>>16)&255,(v>>8)&255,v&255)
def centered(draw,x,y,text,font,ink):
    draw.text((x,y),text,anchor='mt',font=font,fill=ink)
def icon(d,dest,cx,cy,size,ink):
    def p(x,y):return (cx+(x-.5)*size,cy+(y-.5)*size)
    def line(a,b,c,e):d.line([p(a,b),p(c,e)],fill=ink,width=max(1,round(size*.055)))
    def box(a,b,c,e):d.rounded_rectangle([p(a,b),p(c,e)],radius=1,outline=ink,width=max(1,round(size*.055)))
    def circle(x,y,r):d.ellipse([p(x-r,y-r),p(x+r,y+r)],outline=ink,width=max(1,round(size*.055)))
    if dest==1:
        for x in [.12,.58]:
            for y in [.12,.58]:box(x,y,x+.3,y+.3)
        for y in [.27,.73]:line(.42,y,.58,y)
        for x in [.27,.73]:line(x,.42,x,.58)
    elif dest==2:
        circle(.40,.58,.30)
        for a,b,c,e in[(.42,.56,.82,.16),(.82,.16,.94,.28),(.94,.28,.54,.68),(.54,.68,.36,.74),(.36,.74,.42,.56),(.73,.25,.85,.37)]:line(a,b,c,e)
    elif dest==3:
        box(.2,.09,.8,.91)
        for i in range(3):circle(.34,.29+i*.21,.035);line(.47,.29+i*.21,.69,.29+i*.21)
    elif dest==4:
        circle(.5,.5,.37);line(.5,.06,.5,.17);line(.5,.83,.5,.94);line(.06,.5,.17,.5);line(.83,.5,.94,.5)
        line(.64,.27,.55,.55);line(.55,.55,.27,.64);line(.27,.64,.64,.27)
    elif dest==5:
        for y in [.10,.375,.65]:box(.15,y,.85,y+.25)
        for y in [.225,.5,.775]:line(.27,y,.37,y);line(.59,y,.73,y)
    else: pass
# In settings line icon use the same three vertical control positions as the plugin.
def settings(d,cx,cy,size,ink):
    def p(x,y):return (cx+(x-.5)*size,cy+(y-.5)*size)
    sw=max(1,round(size*.055))
    for i,x in enumerate([.67,.33,.67]):
        y=.23+i*.27;d.line([p(.12,y),p(x-.13,y)],fill=ink,width=sw);d.line([p(x+.13,y),p(.88,y)],fill=ink,width=sw);d.ellipse([p(x-.12,y-.12),p(x+.12,y+.12)],outline=ink,width=sw)
for m in models:
    w,h,font=m['Width'],m['Height'],m['Font'];p={k:rgb(v) for k,v in m["Palette"].items() if isinstance(v,int)}
    base=Image.new('RGB',(w,h),p["Window"]);d=ImageDraw.Draw(base)
    d.rectangle((0,0,w,28),fill=p["Surface"])
    d.text((12,4),"Xaiver Draw｜機制工作台",font=ff(font),fill=p["Text"])
    # native top tab row; at narrow width indicate horizontal scrolling.
    x=13;y=32
    for name in ['首頁','模組','快速繪圖','即時戰場','戰鬥記錄','圖形資料庫','設定與說明']:
        tw=d.textlength(name,font=ff(font))+16
        if x+tw>w-18:
            d.text((w-19,y+3),"›",font=ff(font),fill=p["Text"]);break
        d.rounded_rectangle((x,y,x+tw,y+font*1.6),3,fill=p["Selected"] if name=='首頁' else p["Surface"])
        d.text((x+8,y+1),name,font=ff(font),fill=p["Text"]);x+=tw+4
    y+=font*1.6+8
    # Render scrollable content taller than viewport, then visibly crop only viewport.
    content=Image.new('RGB',(w,1600),p["Window"]);c=ImageDraw.Draw(content)
    logo=Image.open(root/"assets/icon.png").convert("RGBA");size=round(m["Logo"]);logo=logo.resize((size,size),Image.Resampling.LANCZOS)
    yy=5;content.paste(logo,((w-size)//2,yy),logo);yy+=size+3
    for t,sc,k in [('Xaiver Draw',1.45,'Accent'),('本機機制視覺化與自訂繪圖',1,'Text'),('v0.1.20.0｜Xaiver｜Maintained by Xiaoye',1,'Muted')]:
        f=ff(font*sc)
        if c.textlength(t,font=f)>w-36 and 'Maintained' in t:
            for a in ['v0.1.20.0｜Xaiver','Maintained by Xiaoye']:
                centered(c,w/2,round(yy),a,f,p[k]);yy+=font*sc*1.12+4
        else:centered(c,w/2,round(yy),t,f,p[k]);yy+=font*sc*1.12+4
    link="GitHub 專案網址（複製）";f=ff(font);tw=c.textlength(link,font=f)+12
    c.rounded_rectangle((w/2-tw/2,yy,w/2+tw/2,yy+font*1.4),4,fill=p["Raised"])
    centered(c,w/2,round(yy+1),link,f,p["Text"]);yy+=font*1.4+10
    for card in m["Cards"]:
        l=card["Geometry"];x=(w-l["Width"])/2;hrow=l["Height"]
        c.rounded_rectangle((x,yy,x+l["Width"],yy+hrow),5,fill=p["Raised"],outline=p["Border"])
        cx=x+l["Padding"]+l["IconSize"]/2;cy=yy+hrow/2
        if l["ShowGlyphs"]:
            (settings if card["Destination"]==6 else lambda d,cx,cy,sz,ink:icon(d,card["Destination"],cx,cy,sz,ink))(c,cx,cy,l["IconSize"]*.88,p["Accent"])
            ax=x+l["ChevronX"];a=font*.25;c.line((ax-a,cy-a*1.45,ax+a,cy,ax-a,cy+a*1.45),width=2,fill=p["Muted"])
        ty=yy+l["TextTop"]
        for t in card["Title"]:
            c.text((x+l["TextX"],ty),t,anchor="lt",font=ff(l["TitleFont"]),fill=p["Text"]);ty+=l["TitleLine"]
        for t in card["Detail"]:
            c.text((x+l["TextX"],ty),t,anchor="lt",font=ff(l["DetailFont"]),fill=p["Muted"]);ty+=l["DetailLine"]
        yy+=hrow+4
    for t in ['全域讀條：停用｜已選 0/62｜等待遊戲資料','內建機制非完整覆蓋；詳細狀態與全域開關請見設定。']:
        if c.textlength(t,font=ff(font))<=w-36:centered(c,w/2,round(yy+3),t,ff(font),p["Muted"]);yy+=font*1.2+4
    viewheight=h-round(y)-23
    base.paste(content.crop((0,0,w,viewheight)),(0,round(y)))
    if yy>viewheight:d.rectangle((w-7,round(y),w-3,h-24),fill=p["Surface"]);d.rectangle((w-7,round(y),w-3,round(y+viewheight*viewheight/yy)),fill=p["Border"])
    d.rectangle((0,h-22,w,h),fill=p["Surface"])
    d.text((10,h-19),"離線版面示意｜非遊戲實機畫面",font=ff(12),fill=p["Muted"])
    base.save(out/f"Draw20-home-{w}-{int(font)}.png")
