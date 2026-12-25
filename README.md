# Hawks's Ballistic Shield

SPT 5.0.0 · Version 1.0.0

![Kollontay’s guards on Streets of Tarkov](screenshots/Streets.png)

Hawks's Ballistic Shield 1.0.0 brings all five original shields to SPT 5.0.0 and adds the G52 tactical flash shield. Press the equipped shield’s slot key again to trigger the G52 flash, toggle the HRT flashlight or cycle the Vant VM between steady light, strobe and off. The G52 and both Vant LM models now let you aim through your pistol’s iron sights or mounted optic. The Vant shields are 15% larger, with revised grips, clearer sightlines and independent pistol and shield movement while sprinting. Reloading a magazine-fed pistol behind a shield now takes about 25% longer than a normal reload. This release improves melee interception, backpack clearance and inspection details, and updates Fika synchronization for shield condition, viewport cracks and lighting.

## Building the plugins

Use the .NET 10 SDK. Set SPTRoot to the SPT installation directory. Set FikaAssembly to the path of Fika.Core.dll for the optional adapter.

```powershell
dotnet build Client -c Release
dotnet build Server -c Release
dotnet build Fika -c Release
```

The client embeds five motion tracks. The Fika output is loaded as Hawks.Shields.Fika.module when Fika is present. The Unity project and preparation scripts in this repository document the earlier asset workflow. They do not rebuild the complete 1.0.0 asset set.

## Shields

| Shield | Body class | Body durability | Viewport class | Viewport durability |
| --- | ---: | ---: | ---: | ---: |
| Ballistic shield | 3 | 500 | 3 | 100 |
| HRT | 4.5 | 400 | 3 | 100 |
| Vant LM C | 5 | 350 | — | — |
| Vant LM O | 5 | 350 | — | — |
| Vant VM | 5 | 400 | 5 | 200 |
| G52 | 4.5 | 400 | 3 | 100 |

Thanks to [Agoelia](https://sp-mod.com/user/7683/agoelia) for the Vant shields. The police and HRT shields are from Ready or Not. The G52 is from Rainbow Six Siege.
