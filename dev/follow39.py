# Keep the existing preference and IPC mapping. A legacy Player treats "2"
# as smooth, and a legacy World ignores bit 8 and honours the smooth bit.
p=sub(p,'public bool smooth37 = true;', '''public bool smooth37 = true;
    internal bool range39;
    internal int FollowMode => range39 ? 2 : (smooth37 ? 1 : 0);''')
p=sub(p,'Lyrics.smooth37 ? "true" : "false"', 'Lyrics.FollowMode.ToString(CultureInfo.InvariantCulture)')
p=sub(p,'case "smooth37:1":', '''case "smooth37:2":
                Lyrics.SetFollowMode(2);
                dirty = true;
                return;
            case "smooth37:1":''')
p=sub(p,'public void SetSmooth(bool enabled)\n\t{\n\t\tsmooth37 = enabled;', '''public void SetSmooth(bool enabled) => SetFollowMode(enabled ? 1 : 0);

    internal void SetFollowMode(int mode)
    {
        if ((uint)mode > 2u) return;
        smooth37 = mode != 0;
        range39 = mode == 2;''')
p=sub(p,'File.WriteAllText(FollowFile, enabled ? "1" : "0");',
      'File.WriteAllText(FollowFile, FollowMode.ToString(CultureInfo.InvariantCulture));')
p=sub(p,'smooth37 = File.ReadAllText(FollowFile).Trim() != "0";', '''string saved = File.ReadAllText(FollowFile).Trim();
                smooth37 = saved != "0";
                range39 = saved == "2";''')

# A short scrub can be smaller than the normal clock-jump detector. Invalidate
# the active line token, without sending any transport command to the player.
ui=sub(ui,'resetClock13();lastSeek=Date.now();', '''resetClock13();lastSeek=Date.now();
 if(smooth37===2&&!window.client7?.active&&(local||webTrack))raw('lyseek39:'+stream);''')
p=sub(p,'if (array[0] == "lystart" && array.Length == 3', '''if (array[0] == "lyseek39" && array.Length == 2 && result2 == generation && range39)
            {
                prior26 = pending26 = 0;
                current = -1;
                return;
            }
            if (array[0] == "lystart" && array.Length == 3''')

# 3276..3279 was unused, between voice (3272) and the glyph acknowledgement
# (3280). Store the *interval between onsets*, never the release-padded life.
# External() invents a row length for rendering; it cannot predict an onset.
p=sub(p,'fonts.Update(pipe, text, next);', '''fonts.Update(pipe, text, next);
                long onset = range39 && liveRow < 0 && num2 + 1 < lines.Count && lines[num2 + 1].text.Length > 0
                    ? lines[num2 + 1].at - lines[num2].at : 0;
                int nextAt = onset > 0 && onset <= 62000 ? (int)onset : 0;''')
p=sub(p,'fonts.id, fonts.path, smooth37);','fonts.id, fonts.path, smooth37, range39, nextAt);')
p=sub(p,'string path = "", bool smooth = false)', 'string path = "", bool smooth = false, bool range = false, int nextAt = 0)')
p=sub(p,'| (smooth ? 64 : 0));','| (range ? 0x140 : smooth ? 0x40 : 0));')
p=sub(p,'data.Write(3272L, voice);','data.Write(3272L, voice);\n\t\tdata.Write(3276L, range ? nextAt : 0);')

# Three explicit, mutually exclusive choices. Use the same command family
# also when logged out or following an external desktop session.
ui=rewrite_between(ui,'<button id="smooth37"', '<button id="go30">', '''<section id="smooth37" role="group" aria-label="世界歌词位置" aria-describedby="smoothState37">
<button data-follow="0">世界固定</button><button data-follow="1">平滑跟随</button><button data-follow="2">范围跟随</button>
</section><small id="smoothState37" aria-live="polite"></small>
''')
ui=rewrite_between(ui,'let smooth37=INIT_SMOOTH37;', 'let owner38', '''let smooth37=INIT_SMOOTH37;
function showSmooth37(){
 for(const button of $('smooth37').children)button.setAttribute('aria-pressed',String(+button.dataset.follow===smooth37));
 put('smoothState37',['每句固定在原处，随视角进出画面','歌词随猎人和镜头平滑移动','走远时淡出，在镜头前重现。短句尽量留在原处'][smooth37])
}
showSmooth37();
for(const button of $('smooth37').children)button.onclick=()=>{
 const mode=+button.dataset.follow;
 if(smooth37===mode)return;
 smooth37=mode;showSmooth37();raw('smooth37:'+mode);redraw22()
};
''')
ui=sub(ui,'#lyricsMenu.typing30>', '''#lyricsMenu #smooth37{display:flex;gap:4px;padding:3px;border-radius:12px;background:var(--glass);border:1px solid var(--hair)}
#lyricsMenu #smooth37 button{flex:1;white-space:nowrap;margin:0;padding:7px 3px;gap:0;justify-content:center;color:var(--fg);font-size:14px;border-radius:9px}
#lyricsMenu #smooth37 button[aria-pressed=true]{font-weight:600;color:var(--tint);background:var(--glass);border-color:var(--tint)}
#lyricsMenu #smooth37 button[aria-pressed=true]:after{content:none}
#lyricsMenu #smoothState37{font-size:12px;line-height:1.45;color:var(--fg);opacity:.8;padding:6px 5px 8px}
#lyricsMenu.typing30>''')
