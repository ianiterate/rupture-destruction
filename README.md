# Rupture for Godot, ready to use

Buildings that come down by their own weight. Needs Godot 4.8 in its .NET edition, and the .NET 10 SDK.

1. Put the folder `addons/rupture` in your project.
2. Build once, with the hammer at the top right. Godot makes the C# project the first time you ask it to.
3. Switch Rupture on under Project Settings > Plugins.
4. Put `<TieredPGO>false</TieredPGO>` in the first `<PropertyGroup>` of that C# project (the `.csproj` file): the first breaks are smoother then. The manual says why.

Then follow [the manual](https://github.com/ianiterate/rupture-destruction/blob/main/godot/docs/manual.md).

This folder is made from the [main branch](https://github.com/ianiterate/rupture-destruction), where Rupture is worked on. The terms are in
[LICENSE.md](LICENSE.md): free for what earns no money, [$15 once](https://ianthedev.itch.io/rupture-licence) to earn money with it.
