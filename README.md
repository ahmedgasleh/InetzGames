# iNetz Games

The .NET 10 solution is `INetz.Games.sln`. Its root namespace is `INetz.Games`
and its primary domain is `games.inetz.ca`.

The .NET MAUI app displays **iNetz Games** and uses application ID
`ca.inetz.games`. Both Somali (`so`) and English (`en`) are required languages.

## Game modules

Use one project and matching namespace per independent game. Sha uses
`INetz.Games.Sha`. Future modules use `INetz.Games.FourDeks` for **4Deks**
and `INetz.Games.Domino` for Domino. Shared game abstractions live in
`INetz.Games.Abstractions`.
