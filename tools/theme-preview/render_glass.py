"""Offline design render from actual C# GlassCatalog JSON; no game capture/refraction or screenshots."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import json,sys,numpy as np
repo=Path(__file__).resolve().parents[2];out=Path(sys.argv[2]);out.mkdir(parents=True,exist_ok=True)
looks=json.loads(Path(sys.argv[1]).read_text())
fontpath='/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc'
small=ImageFont.truetype(fontpath,15,index=3);body=ImageFont.truetype(fontpath,17,index=3)
header=ImageFont.truetype(fontpath,18,index=3)
def rgb(v):return ((v>>16)&255,(v>>8)&255,v&255)
def overlay(im,bounds,color,opacity,r=8):
    layer=Image.new("RGBA",im.size,(0,0,0,0));draw=ImageDraw.Draw(layer)
    draw.rounded_rectangle(bounds,r,fill=(*rgb(color),round(opacity*255)))
    im.alpha_composite(layer)
def background(w,h):
    # Deliberate synthetic light/dark stripes, not footage: transparence is measurable on both endpoints.
    img=Image.new("RGBA",(w,h),(18,26,43,255));d=ImageDraw.Draw(img)
    d.polygon([(w*.47,0),(w,0),(w,h),(w*.21,h)],fill=(229,234,240,255))
    d.polygon([(0,h*.8),(w,h*.2),(w,h*.48),(0,h)],fill=(86,133,157,255))
    return img
def glass(g,w,h,margin=8):
    im=background(w,h);p=g["Palette"];a=margin;b=w-margin-1;c=h-margin-1;r=min(24,(w-2*margin)//2,(h-2*margin)//2)
    overlay(im,(a,a,b,c),p["Window"],g["BodyOpacity"],r)
    # Rotation-style bilinear matte wash: 0 at rounded inset, 7.5% at .64/.37 center.
    x0,y0=a+r,a+r;x1,y1=b-r,c-r
    if x1>x0 and y1>y0:
        xs=np.linspace(0,1,x1-x0+1);ys=np.linspace(0,1,y1-y0+1)
        wx=np.where(xs<=.64,xs/.64,(1-xs)/.36);wy=np.where(ys<=.37,ys/.37,(1-ys)/.63)
        alpha=(np.outer(wy,wx)*.075*255).astype("uint8")
        arr=np.zeros((len(ys),len(xs),4),dtype="uint8");arr[:,:,:3]=rgb(g["Wash"]);arr[:,:,3]=alpha
        im.alpha_composite(Image.fromarray(arr),(x0,y0))
    rim=Image.new("RGBA",im.size,(0,0,0,0));d=ImageDraw.Draw(rim)
    d.rounded_rectangle((a+1,a+1,b-1,c-1),max(0,r-1),outline=(*rgb(p["Border"]),212),width=2)
    d.rounded_rectangle((a+4,a+4,b-4,c-4),max(0,r-4),outline=(*rgb(p["Border"]),87),width=1)
    xx=a+r;end=b-r
    for i in range(4):d.line((xx,a+8+i,end,a+8+i),fill=(*rgb(g["RawAccent"]),84-i*17),width=1)
    d.rounded_rectangle((end-18,a+8,end,a+10),1,fill=(*rgb(g["RawAccent"]),110))
    im.alpha_composite(rim);return im
def text(im,x,y,s,p,ink="Text",f=body):ImageDraw.Draw(im).text((x,y),s,fill=rgb(p[ink]),font=f)
def button(im,bounds,label,g):
    p=g["Palette"];overlay(im,bounds,p["Raised"],g["ControlOpacity"],8)
    d=ImageDraw.Draw(im);d.rounded_rectangle(bounds,8,outline=rgb(p["Border"]),width=1)
    text(im,bounds[0]+9,bounds[1]+5,label,p)
def sample(g):
    im=glass(g,300,155);p=g["Palette"]
    text(im,22,22,g["Name"],p,"Accent",header)
    text(im,22,49,"正常文字・玻璃底色",p,"Text",small)
    button(im,(22,76,275,108),"設定與說明",g)
    text(im,23,119,f"底色 65%  實際 α {g['BodyOpacity']:.2f}",p,"Muted",small)
    return im
sheet=Image.new("RGB",(1200,7*155+38),(18,20,28));d=ImageDraw.Draw(sheet)
d.text((12,8),"Xaiver Draw 0.1.8.0｜14 款・晝出 / 夜幕｜離線玻璃示意",fill=(230,240,255),font=header)
for i,g in enumerate(looks):sheet.paste(sample(g).convert("RGB"),((i%4)*300,38+(i//4)*155))
sheet.save(out/"14-families-day-night.png")
def home(g,w,h,name):
    p=g["Palette"];im=glass(g,w,h,0);d=ImageDraw.Draw(im)
    d.rounded_rectangle((1,1,w-2,31),10,fill=rgb(p["Surface"]))
    text(im,14,5,"Xaiver Draw｜機制工作台",p)
    text(im,16,45,"XAIVER / DRAW　機制視覺化工作台",p,"Accent")
    text(im,16,71,"輪廓是自訂預覽，不是正式傷害判定。",p)
    button(im,(16,99,160,130),"設定與說明",g)
    text(im,16,143,"首頁　模組　快速繪圖　即時戰場　戰鬥記錄　資料庫",p,"Text",small)
    text(im,16,178,"Xaiver Draw",p,"Accent")
    icon=Image.open(repo/"assets/icon.png").convert("RGBA");icon.thumbnail((64,64));im.alpha_composite(icon,(16,206))
    text(im,92,206,"v0.1.8.0｜機制視覺化工作台",p)
    text(im,92,232,"主題："+g["Name"],p)
    text(im,92,258,"本機觀察與自訂機制預覽",p)
    text(im,16,298,"工作區",p,"Accent")
    entries=[("模組","絕本分階段與自訂規則"),("快速繪圖","新增讀條規則或手動畫布"),("戰鬥記錄","本機觀察、篩選及匯出"),("即時戰場","地圖、角色與回放"),("資料庫","觀察技能、圖形範本與分享"),("設定","主題配色與功能說明")]
    y=328
    for title,detail in entries:
        button(im,(16,y,186,y+31),title,g)
        if w>=510:text(im,197,y+5,detail,p);y+=38
        else:text(im,16,y+37,detail,p);y+=66
    if y+24<h:text(im,16,y+7,"本機狀態：規則 0　戰鬥事件 0　錄製 0 幀",p)
    else:ImageDraw.Draw(im).rectangle((w-8,35,w-5,h-8),fill=rgb(p["Border"]))
    im.convert("RGB").save(out/name)
home(next(g for g in looks if g["Family"]["Id"]=="Quantum Violet" and not g["Light"]),850,700,"night-850.png")
home(next(g for g in looks if g["Family"]["Id"]=="Lunar Frost" and g["Light"]),465,700,"day-465.png")
