# Format de la base de joueurs

- **Source de verite : `Resources/Data/database.json`** (importeurs `tools/DbImport`, `tools/DbExtend`, editions a la main). C'est le seul fichier a modifier.
- **Derive : `Resources/Data/database-compact.bytes`** (~11 Mo contre ~71 Mo), genere par `tools/DbCompact`. Les 28 195 joueurs y sont encodes en binaire (table de chaines internees, entiers a longueur variable, attributs en octets) ; le reste de la base (clubs, championnats, calendrier, agents libres...) y est copie en JSON (~4 Mo). Codec pur C# : `Core/CompactDatabase.cs`.
- `TouchlineCatalogue.Load` lit le fichier compact et se replie sur `database.json` s'il est absent ou illisible. Le resultat est identique.

## Apres toute modification de `database.json`

```
dotnet run -c Release --project tools/DbCompact          # regenere database-compact.bytes
dotnet run -c Release --project tools/DbCompact -- --check   # verifie seulement (code retour 1 si perime)
```

Le test `CompactDatabaseTests` echoue si le fichier compact est perime (empreinte SHA-256 de `database.json`), s'il differe du JSON sur un champ de la base, ou si un champ est ajoute a `PlayerData` sans etre ajoute au codec (puis incrementer `Version` si le format change).
