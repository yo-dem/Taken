# Costruire un livello con i pezzi

Un pezzo è una scena in `scenes/pieces/` che si trascina nel livello e si disegna da sola, nell'editor come
nel gioco. Per ora c'è la casa.

## Prima volta

1. Compila il progetto (il martello in alto a destra, o Alt+B): senza, l'editor non conosce i pezzi.
2. Apri `scenes/levels/courtyard.tscn`. Se era già aperta, chiudila e riaprila.
3. Trascina `scenes/pieces/house.tscn` dal pannello FileSystem alla vista 3D.
4. Sposta la casa con le frecce colorate: si aggancia da sola alla griglia, ogni mezzo metro.
5. F6 per girarci dentro col gatto.

La facciata guarda verso la freccia blu (z). Per girare la casa usa Rotation Y nell'Inspector, a passi di
90: gira attorno al suo spigolo davanti a sinistra. Ctrl+D la duplica.

## Proprietà della casa (Inspector)

| Proprietà | Cosa fa |
|---|---|
| Wide, High, Deep | larghezza, altezza, profondità in metri |
| Wall | intonaco (Plaster), mattoni (Bricks) o a caso (ByChance) |
| Colour, Age | colore del muro; quanto è vecchio e sporco |
| Below | pianterreno: negozio (Shop, da 3 m), saracinesca (Shutter, da 2 m), porta (Door), niente (Bare) |
| Shop Holds | cosa c'è in vetrina: bar, magazzino, officina, lavanderia, abiti, fiori |
| Awning | tenda sopra la vetrina |
| Lit | quante finestre sono accese |
| Bills, Air Conditioners, Drainpipe | manifesti e scritte, condizionatori, pluviale |
| Variant | un altro numero, un'altra casa dello stesso tipo |
| On Grid | si aggancia alla griglia |

## Il livello

Il nodo in cima (`Stage`) mette cielo, luna, foschia e terreno. `Work Light` dà più luce solo nell'editor:
spegnila per vedere la notte vera. `Moonlight` è la luna nel gioco, `Ground Size` la misura del terreno.
Il nodo `Start` è dove parte il gatto, che guarda verso la sua freccia blu.

Per un livello nuovo: duplica `courtyard.tscn` nel pannello FileSystem.
