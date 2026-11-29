#!/usr/bin/env python3
"""Build the two UI mockup HTML files (v0.4: silhouette bg, small char,
aim info beside character, enemy off-screen)."""
import base64

idle = open("/tmp/lylv2_idle.b64").read()
atk = open("/tmp/lylv2_attack.b64").read()

bgcss = """
*{margin:0;padding:0;box-sizing:border-box;font-family:'PingFang SC','Hiragino Sans GB',sans-serif}
.screen{width:1536px;height:864px;position:relative;overflow:hidden}
.sky{position:absolute;inset:0;background:#C9CDD0}
.ground{position:absolute;left:0;right:0;bottom:0;height:120px;background:#B3AEA2}
.houses{position:absolute;bottom:118px;left:0;right:0;height:420px;display:flex;align-items:flex-end;gap:26px;padding:0 30px}
.h{flex:1;display:flex;flex-direction:column;justify-content:flex-end;position:relative}
.h .roof{height:64px;clip-path:polygon(0 55%,18% 0,82% 0,100% 55%,100% 100%,0 100%)}
.h .body{height:260px;border-radius:6px 6px 0 0;position:relative}
.h .door{position:absolute;bottom:0;left:50%;transform:translateX(-50%);width:34%;height:44%;border-radius:10px 10px 0 0}
.h .gable{position:absolute;top:-44px;left:12%;width:76%;height:56px;clip-path:polygon(50% 0,100% 100%,0 100%)}
.c1{background:#AEB4B8}.c2{background:#9FA6AB}.c3{background:#B8BEC2}
.d1{background:#8B9297}.d2{background:#7F868C}
"""

def houses_html():
    cols = ["c1", "c2", "c3", "c2", "c1", "c3"]
    out = []
    for i, c in enumerate(cols):
        dk = "d1" if i % 2 else "d2"
        out.append('<div class="h"><div class="gable ' + c + '"></div>'
                   '<div class="roof ' + dk + '"></div>'
                   '<div class="body ' + c + '"><div class="door ' + dk + '"></div></div></div>')
    return "".join(out)

common = """
.chip{border:3px solid #3A3F44;border-radius:999px;background:#F4F0E6;display:flex;align-items:center;gap:8px;padding:5px 16px;font-weight:800;color:#2E3236;font-size:20px}
.dot{width:22px;height:22px;border-radius:50%;border:3px solid #3A3F44;display:inline-block}
.panel{background:#F4F0E6;border:4px solid #3A3F44;border-radius:16px;box-shadow:5px 5px 0 rgba(40,44,48,.3);font-weight:800;color:#2E3236}
.btn{border:4px solid #3A3F44;border-radius:14px;box-shadow:4px 4px 0 rgba(40,44,48,.4);display:flex;align-items:center;justify-content:center;font-weight:900}
.small{font-size:16px;color:#5A5F63;font-weight:700}
.title-cn{font-weight:900;color:#2E3236}
.ver{position:absolute;right:24px;bottom:10px;font-size:14px;color:#5A5F63;z-index:9}
"""

houses = houses_html()

# ================= battle =================
battle_css = """
.hudtop{position:absolute;top:18px;left:0;right:0;display:flex;justify-content:space-between;align-items:center;padding:0 26px;z-index:8}
.hp{background:#F4F0E6;border:4px solid #3A3F44;border-radius:12px;padding:8px 14px;width:360px}
.hp .nm{display:flex;justify-content:space-between;font-weight:900;color:#2E3236;font-size:17px;margin-bottom:5px}
.hp .bar{height:16px;border:3px solid #3A3F44;border-radius:999px;background:#D8D2C2;overflow:hidden}
.hp .fill{height:100%;border-radius:999px}
.stage{background:#2E3236;color:#F4F0E6;border-radius:999px;padding:7px 22px;font-size:16px;font-weight:800;border:3px solid #3A3F44}
.turnband{position:absolute;top:74px;left:50%;transform:translateX(-50%);background:#C8392B;color:#FFF7E8;border:4px solid #3A3F44;border-radius:12px;padding:5px 26px;font-size:22px;font-weight:900;letter-spacing:6px;box-shadow:4px 4px 0 rgba(40,44,48,.4);z-index:8}
.pause{position:absolute;top:88px;right:28px;width:50px;height:50px;background:#F4F0E6;border:4px solid #3A3F44;border-radius:12px;display:flex;align-items:center;justify-content:center;font-size:20px;font-weight:900;color:#2E3236;z-index:8}
.charwrap{position:absolute;left:100px;bottom:96px;z-index:4}
.charwrap img{width:360px;filter:drop-shadow(6px 6px 0 rgba(40,44,48,.22))}
.aimtag{position:absolute;left:420px;bottom:430px;background:#F4F0E6;border:4px solid #3A3F44;border-radius:14px;padding:10px 18px;z-index:6;box-shadow:4px 4px 0 rgba(40,44,48,.35)}
.aimtag .t1{font-size:24px;font-weight:900;color:#2E3236}
.aimtag .t2{font-size:16px;font-weight:800;color:#5A5F63;margin-top:2px}
.gauge{position:absolute;left:420px;bottom:390px;width:280px;z-index:6}
.gauge .bar{height:20px;border:4px solid #3A3F44;border-radius:999px;background:#D8D2C2;overflow:hidden}
.gauge .fill{height:100%;width:68%;background:linear-gradient(90deg,#73B9E8,#F26B47)}
.gauge .hint{margin-top:5px;font-size:15px;font-weight:800;color:#2E3236}
.edge{position:absolute;right:14px;top:46%;background:#C8392B;color:#FFF7E8;border:4px solid #3A3F44;border-radius:999px 0 0 999px;padding:12px 18px 12px 24px;font-size:19px;font-weight:900;letter-spacing:2px;z-index:8;box-shadow:4px 4px 0 rgba(40,44,48,.35)}
.itembar{position:absolute;bottom:22px;right:24px;display:flex;gap:12px;z-index:8}
.ib{width:92px;height:92px;background:#F4F0E6;border:4px solid #3A3F44;border-radius:14px;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:2px;font-weight:900;color:#2E3236;font-size:15px;box-shadow:4px 4px 0 rgba(40,44,48,.4);overflow:hidden}
.ib .ic{font-size:30px}
.ib .cnt{font-size:13px;color:#5A5F63}
.wind{position:absolute;bottom:22px;left:26px;background:#F4F0E6;border:3px solid #3A3F44;border-radius:999px;padding:8px 18px;font-size:16px;font-weight:800;color:#2E3236;z-index:8}
"""

battle_body = """
<div class="sky"></div>
<div class="houses">__HOUSES__</div>
<div class="ground"></div>
<svg style="position:absolute;inset:0;z-index:5" width="1536" height="864">
  <path d="M 520 500 Q 980 240 1536 400" fill="none" stroke="#FFF7E8" stroke-width="6" stroke-dasharray="4 20" stroke-linecap="round" opacity=".95"/>
</svg>
<div class="charwrap"><img src="data:image/png;base64,__ATK__"></div>
<div class="gauge"><div class="bar"><div class="fill"></div></div><div class="hint">力度条 · 就在炮旁边</div></div>
<div class="aimtag"><div class="t1">角度 42° · 力度 68%</div><div class="t2">拖动炮尾瞄准</div></div>
<div class="hudtop">
  <div class="hp"><div class="nm"><span>李云龙 · 我方</span><span>86/100</span></div><div class="bar"><div class="fill" style="width:86%;background:#4CAF6E"></div></div></div>
  <div class="stage">第 11 关</div>
  <div class="hp"><div class="nm"><span>山贼刀客 · 敌方（镜头外）</span><span>41/90</span></div><div class="bar"><div class="fill" style="width:45%;background:#D9483B"></div></div></div>
</div>
<div class="turnband">开炮！</div>
<div class="pause">▮▮</div>
<div class="edge">敌方 山贼刀客 620m →</div>
<div class="wind">🌬 西北风 2.4</div>
<div class="itembar">
  <div class="ib"><div class="ic">💊</div>回血丹<div class="cnt">×3</div></div>
  <div class="ib"><div class="ic">💥</div>强力炮弹<div class="cnt">×2</div></div>
  <div class="ib"><div class="ic">🛡️</div>护身符<div class="cnt">×1</div></div>
  <div class="ib"><div class="ic">🔥</div>万炮轰鸣<div class="cnt">68%</div></div>
</div>
"""

battle_html = ('<!DOCTYPE html><html><head><meta charset="utf-8"><style>'
               + bgcss + common + battle_css
               + '</style></head><body><div class="screen">'
               + battle_body.replace("__HOUSES__", houses).replace("__ATK__", atk)
               + '</div></body></html>')
open("/Users/zhangzihao/project/douyin/burst-duel/ArtConcept/_mockup_对战.html", "w").write(battle_html)

# ================= home =================
home_css = """
.resbar{position:absolute;top:20px;left:50%;transform:translateX(-50%);display:flex;gap:14px;z-index:8}
.levelchip{position:absolute;top:26px;left:26px;z-index:8;background:#2E3236;color:#FFF7E8;border:4px solid #3A3F44;border-radius:999px;padding:10px 30px;font-size:34px;font-weight:900;box-shadow:4px 4px 0 rgba(40,44,48,.4)}
.charzone{position:absolute;left:170px;bottom:150px;z-index:4}
.charzone img{width:200px;filter:drop-shadow(6px 6px 0 rgba(40,44,48,.22))}
.nametag{position:absolute;left:225px;bottom:108px;background:#C8392B;color:#FFF7E8;border:4px solid #3A3F44;border-radius:12px;padding:6px 20px;font-size:22px;font-weight:900;letter-spacing:3px;box-shadow:4px 4px 0 rgba(40,44,48,.4);z-index:6}
.rightcol{position:absolute;right:40px;top:64px;width:470px;display:flex;flex-direction:column;gap:14px;z-index:8}
.invrow{display:flex;gap:10px;padding:12px 16px;justify-content:space-between}
.item{display:flex;flex-direction:column;align-items:center;gap:4px;font-size:14px;font-weight:800}
.item .ic{width:48px;height:48px;border:3px solid #3A3F44;border-radius:10px;background:#EFE3C8;display:flex;align-items:center;justify-content:center;font-size:22px}
/* 攻击/生命等级：两个独立大卡片 */
.upcard{display:flex;flex-direction:column;padding:16px 20px;gap:10px}
.upcard .head{display:flex;align-items:center;gap:14px}
.upcard .ic{width:64px;height:64px;border:4px solid #3A3F44;border-radius:14px;display:flex;align-items:center;justify-content:center;font-size:34px}
.upcard .lv{font-size:34px;font-weight:900;color:#2E3236}
.upcard .btn{align-self:stretch;height:60px;font-size:22px}
.atk .ic{background:#FFD9C7}.atk .btn{background:#7FB069}
.hp .ic{background:#FFE3A3}.hp .btn{background:#E8B84B}
.adbtn{width:170px;height:50px;background:#E8B84B;font-size:18px}
.startbtn{height:96px;background:#C8392B;color:#FFF7E8;font-size:44px;letter-spacing:16px;border-radius:18px;border-width:5px;box-shadow:7px 7px 0 rgba(40,44,48,.45);text-shadow:2px 2px 0 rgba(0,0,0,.25)}
"""

home_body = """
<div class="sky"></div>
<div class="houses">__HOUSES__</div>
<div class="ground"></div>
<div class="levelchip">第 11 关</div>
<div class="resbar">
  <div class="chip"><span class="dot" style="background:#E8B84B"></span>12,480</div>
  <div class="chip"><span class="dot" style="background:#8B6F4E"></span>356</div>
</div>
<div class="charzone"><img src="data:image/png;base64,__IDLE__"></div>
<div class="nametag">李云龙</div>
<div class="rightcol">
  <div class="panel upcard atk">
    <div class="head"><div class="ic">⚔️</div><div class="lv">攻击 Lv.4</div></div>
    <div class="btn">升级</div>
  </div>
  <div class="panel upcard hp">
    <div class="head"><div class="ic">❤️</div><div class="lv">生命 Lv.3</div></div>
    <div class="btn">升级</div>
  </div>
  <div class="panel invrow">
    <div class="item"><div class="ic">💊</div>×3</div>
    <div class="item"><div class="ic">💥</div>×2</div>
    <div class="item"><div class="ic">🛡️</div>×1</div>
  </div>
  <div class="panel uprow" style="display:flex;align-items:center;gap:10px;padding:10px 16px"><div style="flex:1"><div class="title-cn" style="font-size:18px">看广告领道具</div></div><div class="btn adbtn">▶ 领取</div></div>
  <div class="btn startbtn">开 战</div>
</div>
<div class="ver">v0.5 概念稿 · Home</div>
"""

home_html = ('<!DOCTYPE html><html><head><meta charset="utf-8"><style>'
             + bgcss + common + home_css
             + '</style></head><body><div class="screen">'
             + home_body.replace("__HOUSES__", houses).replace("__IDLE__", idle)
             + '</div></body></html>')
open("/Users/zhangzihao/project/douyin/burst-duel/ArtConcept/_mockup_首页.html", "w").write(home_html)
print("both mockups written")
