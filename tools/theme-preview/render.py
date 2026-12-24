"""Deterministic design preview using the actual C# palette. Not a live ImGui/game screenshot."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import re,sys
repo=Path(__file__).resolve().parents[2]
out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
raw=(repo/'src/Core/ThemePalette.cs').read_text()
fontpath='/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc'
def font(size):return ImageFont.truetype(fontpath,size,index=3)
small,body,title=font(13),font(16),font(23)
icon=Image.open(repo/'assets/icon.png').convert('RGBA');icon.thumbnail((76,76))
for name,values in re.findall(r'new ThemePalette\("([^"]+)",([^\n]+)\)',raw):
    vals=re.findall('0x[0-9A-Fa-f]{6}',values)
    if len(vals)!=12:continue
    window,surface,raised,hover,selected,border,accent,secondary,text,muted,warning,grid=[tuple(bytes.fromhex(v[2:])) for v in vals]
    im=Image.new('RGB',(850,700),window);d=ImageDraw.Draw(im)
    def box(xy,fill,outline=border,r=7):d.rounded_rectangle(xy,r,fill,outline,width=1)
    def t(x,y,value,colour=text,f=body):d.text((x,y),value,font=f,fill=colour)
    box((0,0,849,699),window,border,10)
    d.rectangle((1,1,848,32),fill=surface)
    t(13,6,'Xaiver Draw｜機制工作台',text,small);t(825,6,'×',muted,small)
    t(16,43,'XAIVER / DRAW',accent,title);t(245,50,'機制視覺化工作台',muted,small)
    t(16,82,'輪廓是自訂預覽，不是正式傷害判定；無自動操作。',muted,small)
    box((16,108,33,125),raised);t(40,106,'啟用讀條規則',text,small);t(200,106,'未連線／離線設計預覽',muted,small)
    box((16,136,140,162),raised);t(27,139,'設定與說明',text,small)
    tabs=['首頁 Home','模組 Modules','快速繪圖 Quick Draw','即時戰場 Live Map','戰鬥記錄 Fight Log','圖形資料庫 Library']
    x=16
    for i,v in enumerate(tabs):
        w=int(d.textlength(v,font=small))+13
        box((x,170,x+w,196),selected if i==0 else surface,r=5);t(x+6,174,v,accent if i==0 else text,small);x+=w+3
    box((16,205,834,315),surface)
    # Glass-like shaded header using actual endpoints, no claim of blur/refraction.
    for y in range(207,313):
        k=(y-207)/106;c=tuple(round(a*(1-k)+b*k) for a,b in zip(raised,surface))
        d.line((20,y,830,y),fill=c)
    d.line((27,207,821,207),fill=secondary,width=1)
    im.paste(icon,(28,222),icon);t(120,218,'Xaiver Draw',accent,title);t(120,250,'v0.1.6.0｜繁中機制視覺化工作台',text,small);t(120,269,'唯讀・本機觀察・原創資料模組',muted,small);t(120,288,name,secondary,small)
    t(18,325,'工作區',accent,body);t(18,347,'選擇要開啟的工具',muted,small)
    cards=[('01  模組','絕本分階段與自訂規則'),('02  快速繪圖','新增讀條規則或手動畫布'),('03  戰鬥記錄','本機觀察、篩選及匯出'),('04  即時戰場','地圖、角色與回放'),('05  資料庫','觀察技能、圖形範本與分享'),('06  設定','主題配色與功能說明')]
    for i,(heading,detail) in enumerate(cards):
        x=16+(i%2)*412;y=371+(i//2)*91
        box((x,y,x+406,y+84),surface);box((x+9,y+9,x+397,y+41),raised,r=6);t(x+17,y+14,heading,text,body);t(x+13,y+53,detail,muted,small)
    t(18,653,'本機狀態',accent,body);t(18,676,'自訂規則 0　｜　戰鬥事件 0　｜　錄製地圖 0 幀',text,small)
    im.save(out/f'{name}.png')
