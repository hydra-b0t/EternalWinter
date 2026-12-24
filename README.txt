EternalWinter
=============

A Sons of the Forest mod that attempts to keep the in-game season
permanently in Winter.

Features
--------
- Overrides the game's season duration values.
- Sets Spring, Summer and Autumn to 0.01 in-game days.
- Sets Winter to 1,000,000 in-game days.
- Does not intentionally modify the game's day counter.
- Does not intentionally modify clock speed.

Technical details
-----------------
The mod uses a native IL2CPP detour on
Sons.Atmosphere.SeasonsManager.GetSeasonDurations.

The hook calls the original game method first, then overrides
the returned season durations.

Installation
------------
1. Install RedLoader.
2. Install EternalWinter in the RedLoader mods directory.
3. Launch Sons of the Forest.

Development
-----------
Build the project using:

    dotnet build .\EternalWinter.csproj -v:minimal

The project targets .NET 6 and uses the game's RedLoader assemblies.

Verification status
-------------------
The native hook has successfully installed, and the override has
executed according to Latest.log.

The actual in-game visual behavior and indefinite Winter persistence
have not been independently verified.

Credits
-------
DetourKit and the native detour approach are adapted from Chronos
by cyace84:

https://github.com/Cyace84/sotf-chronos

The original MIT LICENSE is included and preserved.
The Winter-lock implementation is new code for EternalWinter.
