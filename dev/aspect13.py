# Shared geometry for the two CLR hosts. Keep the web window centred in the
# full client area; Screen22 already mirrors the actual surface at that centre.
shared13 = '\n' + read(dev/'Aspect13.cs') + '\n'
p += shared13
w += shared13

p = sub(p, '''private static Size PanelSize28(Rectangle r)
	{
		int num = Math.Max(1, Math.Min(120, Math.Min((int)((double)r.Width * 0.845 / 16.0), (int)((double)r.Height * 0.845 / 9.0))));
		return new Size(num * 16, num * 9);
	}''', '''private static Size PanelSize28(Rectangle r, float ratio)
    {
        int units = Aspect13.Mode(ratio);
        if (units == 0) units = r.Width >= 2.1 * r.Height ? 21 : 16;
        int k = Math.Max(1, Math.Min(120, Math.Min((int)(r.Width * .845 / units), (int)(r.Height * .845 / 9))));
        return new Size(k * units, k * 9);
    }''')
for arg13 in ('rect', 'rect2'):
    p = sub(p, f'PanelSize28({arg13})', f'PanelSize28({arg13}, site.AspectRatio13())')
p = sub(p, 'hudView5=new[]{area5.Width,area5.Height}', 'hudView5=HudView13(area5)')

w = sub(w, 'screen = new Screen22();', 'WorldAspect13.Load();\n\t\t\tscreen = new Screen22();')
w = sub(w, 'active = new Frame(num, last,', 'WorldAspect13.Observe(projectionMatrix);\n\t\t\t\tactive = new Frame(num, last,')
w = sub(w, 'mem.Write(0L, now);', 'mem.Write(Aspect13.Offset, WorldAspect13.Ratio);\n\t\t\tmem.Write(0L, now);')
w = sub(w, '''float num = Math.Abs(projection.M22 / projection.M11);
		if (!float.IsFinite(num) || Math.Abs(num / 1.7777778f - 1f) > 0.055f || Math.Abs(full.X / (full.Y * num) - 1f) < 0.045f)
		{
			return full;
		}
		return new Vector2(Math.Min(full.X, full.Y * num), Math.Min(full.Y, full.X / num));''',
        'return WorldAspect13.Visible(full, Math.Abs(projection.M22 / projection.M11));')
