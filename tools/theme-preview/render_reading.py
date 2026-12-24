"""Offline responsive typography/layout illustration, not an ImGui or game screenshot."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import re,sys
repo=Path(__file__).resolve().parents[2]
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
palette=re.search(r'new ThemePalette\("夜月曜紫",([^\n]+)\)',(repo/'src/Core/ThemePalette.cs').read_text()).group(1)
window,surface,raised,hover,selected,border,accent,secondary,text,muted,warning,grid=[tuple(bytes.fromhex(v[2:])) for v in re.findall(r'0x[0-9A-Fa-f]{6}',palette)]
body=ImageFont.truetype('/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc',17,index=3)
icon=Image.open(repo/'assets/icon.png').convert('RGBA');icon.thumbnail((76,76))
def render(width,height):
    im=Image.new('RGB',(width,height),window);d=ImageDraw.Draw(im)
    def rect(b,fill,r=6):d.rounded_rectangle(b,r,fill,border,width=1)
    def tx(x,y,s,c=text):d.text((x,y),s,font=body,fill=c)
    def wrap(x,y,s,limit,c=text):
        line=""
        for ch in s:
            if line and d.textlength(line+ch,font=body)>limit:
                tx(x,y,line,c);line="";y+=25
            line+=ch
        if line:tx(x,y,line,c);y+=25
        return y
    rect((0,0,width-1,height-1),window,9);d.rectangle((1,1,width-2,31),fill=surface)
    tx(12,4,"Xaiver Draw｜機制工作台")
    y=42;y=wrap(14,y,"XAIVER / DRAW　機制視覺化工作台",width-28,accent)
    y=wrap(14,y,"輪廓是自訂預覽，不是正式傷害判定。",width-28,muted)
    rect((14,y,161,y+31),raised);tx(22,y+4,"設定與說明");y+=39
    tabs=["首頁","模組","快速繪圖","即時戰場","戰鬥記錄","資料庫"]
    x=14
    for i,v in enumerate(tabs):
        w=int(d.textlength(v,font=body))+14
        if x+w>width-14:x=14;y+=34
        rect((x,y,x+w,y+30),selected if i==0 else surface);tx(x+7,y+4,v);x+=w+4
    y+=37
    narrow=(width-28)<34*17
    hero_h=238 if width-28<26*17 else 136
    rect((14,y,width-14,y+hero_h),surface)
    im.paste(icon,(26,y+12),icon)
    if hero_h>136:
        yy=y+94;xx=26
    else:
        yy=y+10;xx=115
    yy=wrap(xx,yy,"Xaiver Draw",width-xx-26,accent)
    yy=wrap(xx,yy,"v0.1.6.0｜繁中機制視覺化工作台",width-xx-26)
    yy=wrap(xx,yy,"唯讀・本機觀察・原創資料模組",width-xx-26,muted)
    wrap(xx,yy,"夜月曜紫",width-xx-26,secondary)
    y+=hero_h+12;tx(14,y,"工作區",accent);y+=29
    cards=[("模組","絕本分階段與自訂規則"),("快速繪圖","新增讀條規則或手動畫布"),("戰鬥記錄","本機觀察、篩選及匯出"),("即時戰場","地圖、角色與回放"),("資料庫","觀察技能、圖形範本與分享"),("設定","主題配色與功能說明")]
    columns=1 if narrow else 2;cw=(width-28-(columns-1)*8)//columns
    card_h=112
    for i,(t,detail) in enumerate(cards):
        xx=14+(i%columns)*(cw+8);yy=y+(i//columns)*(card_h+8)
        rect((xx,yy,xx+cw,yy+card_h),surface)
        rect((xx+9,yy+9,xx+cw-9,yy+45),raised)
        tx(xx+17,yy+15,f"{i+1:02}  {t}")
        wrap(xx+14,yy+58,detail,cw-28,muted)
    if y+((len(cards)+columns-1)//columns)*(card_h+8)>height:
        d.rectangle((width-7,35,width-4,height-9),fill=raised)
        d.rectangle((width-7,35,width-4,35+height//3),fill=border)
    im.save(out/f"reading-{width}.png")
render(850,700);render(465,700)
