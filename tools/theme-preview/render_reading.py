"""Standard-body-font homepage illustration using the actual C# palette; not a game/ImGui screenshot."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
import re,sys
repo=Path(__file__).resolve().parents[2]
def render(name,width,height,path):
    source=(repo/'src/Core/ThemePalette.cs').read_text()
    palette=re.search(r'new ThemePalette\("'+re.escape(name)+r'",([^\n]+)\)',source).group(1)
    window,surface,raised,hover,selected,border,accent,secondary,text,muted,warning,grid=[tuple(bytes.fromhex(v[2:])) for v in re.findall(r'0x[0-9A-Fa-f]{6}',palette)]
    body=ImageFont.truetype('/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc',17,index=3)
    icon=Image.open(repo/'assets/icon.png').convert('RGBA');icon.thumbnail((64,64))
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
    y=wrap(14,y,"輪廓是自訂預覽，不是正式傷害判定。",width-28,text)
    rect((14,y,161,y+31),raised);tx(22,y+4,"設定與說明");y+=39
    tabs=["首頁","模組","快速繪圖","即時戰場","戰鬥記錄","資料庫"]
    x=14
    for i,v in enumerate(tabs):
        w=int(d.textlength(v,font=body))+14
        if x+w>width-14:x=14;y+=34
        rect((x,y,x+w,y+30),selected if i==0 else surface);tx(x+7,y+4,v,accent if i==0 else text);x+=w+4
    y+=38;tx(14,y,"Xaiver Draw",accent);y+=30
    im.paste(icon,(14,y),icon);yy=y;xx=90
    yy=wrap(xx,yy,"v0.1.7.0｜機制視覺化工作台",width-xx-14)
    yy=wrap(xx,yy,f"主題：{name}",width-xx-14)
    yy=wrap(xx,yy,"本機觀察與自訂機制預覽",width-xx-14)
    y=max(y+64,yy)+14
    d.line((14,y,width-14,y),fill=border);y+=8;tx(14,y,"工作區",accent);y+=30
    entries=[("模組","絕本分階段與自訂規則"),("快速繪圖","新增讀條規則或手動畫布"),("戰鬥記錄","本機觀察、篩選及匯出"),("即時戰場","地圖、角色與回放"),("資料庫","觀察技能、圖形範本與分享"),("設定","主題配色與功能說明")]
    for title,detail in entries:
        rect((14,y,min(184,width-14),y+32),raised);tx(23,y+4,title)
        if width-194>=306:
            yy=wrap(194,y+4,detail,width-208);y=max(y+38,yy+6)
        else:
            y+=37;y=wrap(14,y,detail,width-28)+6
    tx(14,y,"本機狀態",accent);y+=25;wrap(14,y,"自訂規則 0　｜　戰鬥事件 0　｜　錄製地圖 0 幀",width-28)
    if y+25>height:d.rectangle((width-7,35,width-4,height-7),fill=raised);d.rectangle((width-7,35,width-4,35+height//2),fill=border)
    im.save(path)
if __name__=="__main__":
    out=Path(sys.argv[1]);out.mkdir(parents=True,exist_ok=True)
    render("夜月曜紫",850,700,out/"reading-850.png");render("夜月曜紫",465,700,out/"reading-465.png")
