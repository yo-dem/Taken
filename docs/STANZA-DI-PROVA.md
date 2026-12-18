# La stanza di prova

Premendo **F5** in Godot parte la scena principale, `scenes/test_room.tscn`: il gattino in una stanza
grigia di blocchi da 1 m. Il visualizzatore del gatto (pose, gesti, cursori) è sempre
`scenes/cat_viewer.tscn`: aprilo e premi **F6** (avvia la scena aperta).

## Comandi

| Tastiera e mouse | Gamepad | Cosa fa |
|---|---|---|
| WASD o frecce | levetta sinistra | muove il gatto: cammina |
| + Shift | levetta tutta spinta, o dorsale destro | corre |
| + Ctrl | levetta spinta a metà | trotta |
| Spazio | A | salta, solo mentre corre |
| clic, poi mouse | levetta destra | gira la visuale attorno al gatto |
| Esc | | lascia il mouse |
| rotella | | visuale più vicina o più lontana |

Le direzioni sono quelle della telecamera: avanti è "via da me".

## Come è fatta (per leggere il codice)

- `scripts/Game/TestRoom.cs`: costruisce la stanza dal codice. Ogni blocco è uno `StaticBody3D` con
  un `MeshInstance3D` (la forma che si vede) e una `CollisionShape3D` (quella che urta). La lista
  `Blocks` dice dove stanno blocchi e colonne: si può cambiare per provare altre stanze.
- `scripts/Game/CatController.cs`: il gatto come `CharacterBody3D`. I comandi scelgono direzione e
  andatura; il corpo avanza **esattamente** alla velocità con cui le zampe spingono il pavimento,
  così una zampa appoggiata non scivola. `MoveAndSlide()` fa il resto (muri, pavimento).
- `scripts/Game/FollowCamera.cs`: un perno che segue il gatto, con uno `SpringArm3D` che accorcia la
  distanza quando dietro c'è un muro, così la telecamera non lo attraversa.
- `scripts/Game/Controls.cs`: le azioni di input (tasti e gamepad), create dal codice. Si potrebbero
  fare anche in *Progetto > Impostazioni progetto > Mappa input*.

## Cosa manca ancora

- **Curve strette**: in curva le zampe appoggiate restano al loro posto finché possono (fino a 1 cm),
  poi ruotano un poco su se stesse; petto, collo e testa si piegano dentro la curva
  (`scripts/Cat/PaperCat.Turn.cs`). Nelle curve molto strette al passo le gambe si allungano appena.
- **Salire**: niente gradini o blocchi su cui saltare; il salto c'è solo in corsa, in piano.
- **Attesa**: da fermo il gatto respira e si guarda intorno, ma non fa ancora i gesti da solo.
