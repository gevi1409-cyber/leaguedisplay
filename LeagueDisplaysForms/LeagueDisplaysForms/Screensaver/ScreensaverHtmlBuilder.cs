using LeagueDisplaysForms.Models;
using LeagueDisplaysForms.Services;

namespace LeagueDisplaysForms.Screensaver;

public static class ScreensaverHtmlBuilder
{
    /// <param name="cfg">App settings (slide duration, show name, active collection).</param>
    /// <param name="animMap">
    /// Optional lookup of "ChampKey_num" → CDragon video URL for animated splash arts.
    /// Pass an empty dict (or null) to fall back to Ken Burns on all entries.
    /// </param>
    /// <param name="animatedSkinIds">
    /// When non-empty, screensaver runs in "animated-only" mode: playlist contains only
    /// these skins (selected via the FONDOS tab), all rendered as video with Ken Burns fallback.
    /// </param>
    public static string Build(AppSettings cfg,
                               Dictionary<string, string>? animMap = null,
                               List<string>? animatedSkinIds = null)
    {
        animMap ??= new();

        var col    = cfg.GetActiveCollection();
        var champs = DataDragonService.GetFallbackChampions();
        int duration = cfg.SlideSeconds * 1000;
        var showName = cfg.ShowChampName ? "true" : "false";

        // ── Build initial playlist ─────────────────────────────────────────────
        List<string> entries;
        bool doProbe;

        if (animatedSkinIds is { Count: > 0 })
        {
            // FONDOS mode: only the animated skins the user selected, each as video
            entries = animatedSkinIds.Select(id =>
            {
                var parts = id.Split('_');
                var key   = parts[0];
                var num   = parts.Length > 1 && int.TryParse(parts[1], out var n) ? n : 0;
                var name  = champs.FirstOrDefault(c => c.Key == key)?.Name ?? key;
                var vid   = animMap.TryGetValue(id, out var v) ? v : "";
                return $"{{k:\"{key}\",n:\"{name}\",num:{num},skin:\"\",vid:\"{vid}\"}}";
            }).ToList();
            doProbe = false;
        }
        else if (col.IncludeAll || col.SkinIds.Count == 0)
        {
            // All champs with default skin; background probe discovers more skins
            entries = champs.Select(c =>
            {
                var vid = animMap.TryGetValue($"{c.Key}_0", out var v) ? v : "";
                return $"{{k:\"{c.Key}\",n:\"{c.Name}\",num:0,skin:\"\",vid:\"{vid}\"}}";
            }).ToList();
            doProbe = true;
        }
        else
        {
            // Exact skins chosen by the user — no probe needed
            entries = col.SkinIds.Select(id =>
            {
                var parts   = id.Split('_');
                var key     = parts[0];
                var num     = parts.Length > 1 && int.TryParse(parts[1], out var n) ? n : 0;
                var name    = champs.FirstOrDefault(c => c.Key == key)?.Name ?? key;
                var vid     = animMap.TryGetValue($"{key}_{num}", out var v) ? v : "";
                return $"{{k:\"{key}\",n:\"{name}\",num:{num},skin:\"\",vid:\"{vid}\"}}";
            }).ToList();
            doProbe = false;
        }

        var playlistJs = "[" + string.Join(",", entries) + "]";

        // Background probe — discovers extra skins; probed entries have no vid (Ken Burns only)
        string probeJs = doProbe ? """
// Background skin probing — discovers additional skins beyond the defaults
setTimeout(()=>{
  const snap=[...pl];let ci=0;
  (function next(){
    if(ci>=snap.length)return;
    const c=snap[ci++];
    let n=1;
    (function probe(){
      if(n>=30)return;
      const img=new Image();
      img.onload=()=>{
        const at=Math.max(idx+5,Math.floor(Math.random()*pl.length));
        pl.splice(at,0,{k:c.k,n:c.n,num:n,skin:'Skin '+n,vid:''});
        n++;setTimeout(probe,80);
      };
      img.src=IMG+c.k+'_'+n+'.jpg';
    })();
    setTimeout(next,200);
  })();
},5000);
""" : "";

        return $$"""
<!DOCTYPE html>
<html><head>
<meta charset='utf-8'>
<style>
*{margin:0;padding:0;box-sizing:border-box}
html,body{width:100%;height:100%;overflow:hidden;background:#010a13}
/* Shared slot styles — opacity transition creates the crossfade */
.slot{position:absolute;inset:0;opacity:0;transition:opacity 1.6s ease-in-out}
/* Image slots: background-image with Ken Burns transform */
.img-slot{background-size:cover;background-position:center top;will-change:transform,opacity}
/* Video slots: sit above image slots so video fades over static image */
.vid-slot{width:100%;height:100%;object-fit:cover;z-index:1}
.on{opacity:1!important}
#ov{position:absolute;inset:0;background:linear-gradient(to top,rgba(1,10,19,.88) 0%,transparent 38%);pointer-events:none;z-index:5}
#info{position:absolute;bottom:60px;left:60px;opacity:0;transform:translateY(12px);transition:opacity .9s,transform .9s;z-index:6}
#info.show{opacity:1;transform:translateY(0)}
#cn{font:700 50px/1 'Segoe UI',Arial;color:#c8aa6e;letter-spacing:4px;text-transform:uppercase;text-shadow:0 2px 24px rgba(0,0,0,.95)}
#div{width:56px;height:2px;background:#c8aa6e;margin:10px 0;opacity:.7}
#sk{font:13px 'Segoe UI',Arial;color:#9a8460;letter-spacing:5px;text-transform:uppercase;text-shadow:0 1px 10px rgba(0,0,0,.85)}
#bar{position:absolute;bottom:0;left:0;height:2px;background:#c8aa6e;box-shadow:0 0 8px #c8aa6e88;transition:width linear;z-index:7}
#logo{position:absolute;top:36px;right:50px;font:11px 'Segoe UI';color:rgba(200,170,110,.5);letter-spacing:5px;text-transform:uppercase;z-index:6}
</style></head><body>

<!-- Two image slots for Ken Burns crossfade -->
<div id='ia' class='slot img-slot'></div>
<div id='ib' class='slot img-slot'></div>

<!-- Two video slots for animated splash crossfade (z-index:1, on top of image slots) -->
<video id='va' class='slot vid-slot' autoplay muted playsinline loop></video>
<video id='vb' class='slot vid-slot' autoplay muted playsinline loop></video>

<div id='ov'></div>
<div id='info'><div id='cn'></div><div id='div'></div><div id='sk'></div></div>
<div id='logo'>League Displays</div>
<div id='bar' style='width:0'></div>

<script>
const IMG='https://ddragon.leagueoflegends.com/cdn/img/champion/splash/';
const DUR={{duration}};
const SHOW_NAME={{showName}};
const PLAYLIST={{playlistJs}};

function shuffle(a){const r=[...a];for(let i=r.length-1;i>0;i--){const j=Math.floor(Math.random()*(i+1));[r[i],r[j]]=[r[j],r[i]];}return r;}
const pl=shuffle(PLAYLIST.map(x=>({...x})));
let idx=0,timer=null;

const ia=document.getElementById('ia'),ib=document.getElementById('ib');
const va=document.getElementById('va'),vb=document.getElementById('vb');
const cn=document.getElementById('cn'),sk=document.getElementById('sk');
const info=document.getElementById('info'),bar=document.getElementById('bar');

const KB=[[1,1.15,0,-3],[1.15,1,-3,0],[1,1.15,0,3],[1.15,1,3,0]];let kbi=0;
let curSlot=null;

function preload(url,cb){const i=new Image();i.onload=()=>cb(true);i.onerror=()=>cb(false);i.src=url;}

// Cross-fade to nxt, clean up prev, show name, start progress bar, schedule next slide
function activateSlot(nxt,it){
  const prev=curSlot;
  nxt.classList.add('on');
  if(prev&&prev!==nxt)prev.classList.remove('on');
  curSlot=nxt;

  if(SHOW_NAME){
    info.classList.remove('show');
    setTimeout(()=>{cn.textContent=it.n.toUpperCase();sk.textContent=it.skin;info.classList.add('show');},500);
  }
  bar.style.transition='none';bar.style.width='0';
  setTimeout(()=>{bar.style.transition=`width ${DUR}ms linear`;bar.style.width='100%';},30);

  if(timer)clearTimeout(timer);
  timer=setTimeout(()=>{idx++;show(idx);},DUR);

  // After crossfade completes, pause & release any old video slot to free memory
  if(prev&&prev.tagName==='VIDEO'&&prev!==nxt){
    setTimeout(()=>{prev.pause();prev.src='';},1700);
  }
}

// Show an animated video splash; falls back to Ken Burns on load error or timeout
function showVideo(it){
  const nxt=(curSlot===va)?vb:va;
  let done=false;

  // Safety timeout — if video doesn't start within 6 s, use static image
  const to=setTimeout(()=>{
    if(done)return;done=true;
    nxt.src='';
    showStatic(it);
  },6000);

  nxt.onerror=()=>{
    if(done)return;done=true;clearTimeout(to);
    nxt.src='';
    showStatic(it);
  };
  nxt.onloadeddata=()=>{
    if(done)return;done=true;clearTimeout(to);
    try{nxt.play().catch(()=>{});}catch(e){}
    activateSlot(nxt,it);
  };
  nxt.src=it.vid;
  nxt.load();
}

// Show a static splash with Ken Burns pan+zoom animation
function showStatic(it){
  const url=IMG+it.k+'_'+it.num+'.jpg';
  preload(url,ok=>{
    if(!ok){show(idx+1);return;}
    const nxt=(curSlot===ia)?ib:ia;
    nxt.style.backgroundImage=`url(${url})`;
    nxt.style.transform='';
    nxt.offsetWidth; // force reflow so CSS transition restarts from identity

    // Ken Burns: alternate between four pan/zoom presets
    kbi=(kbi+1)%4;const[s0,s1,tx0,tx1]=KB[kbi];
    const t0=Date.now(),kd=DUR+2000;
    (function anim(){
      const p=Math.min((Date.now()-t0)/kd,1);
      const s=s0+(s1-s0)*p,tx=tx0+(tx1-tx0)*p;
      nxt.style.transform=`scale(${s}) translate(${tx}%,${-tx*0.5}%)`;
      if(p<1)requestAnimationFrame(anim);
    })();

    activateSlot(nxt,it);
  });
}

function show(i){
  const it=pl[i%pl.length];
  if(it.vid)showVideo(it);
  else showStatic(it);
}

show(idx);
{{probeJs}}
</script></body></html>
""";
    }
}
