# Fase 0 — Le basi

Obiettivo: imparare **solo** ciò che serve a questo gioco, in circa **30 ore** (tre settimane a 10 ore
a settimana). Alla fine sai muoverti in Godot quanto basta per iniziare il primo prototipo.

Niente Blender: i pezzi dei livelli si fanno nell'editor di Godot o con piccoli generatori in C#, e il
gatto lo generiamo dal codice a pezzi rigidi (stile papercraft). Blender resta un piano B solo per
rifinire il gatto, se un giorno servirà.

Regola generale: ogni esercizio produce qualcosa che somiglia a un pezzo del nostro gioco.
Non serve finire i corsi ufficiali per intero.

## Settimana 1 — L'editor e i nodi (~10 h)

1. **Guida ufficiale di Godot, sezione "Getting started"** (docs.godotengine.org): i capitoli su
   nodi, scene, istanze e script. Saltare quelli sul 2D.
2. **"C# basics"** nella stessa documentazione: come si scrive uno script C# in Godot, i metodi
   `_Ready`, `_Process`, `_PhysicsProcess`, i segnali.
3. **Esercizio**: una scena con un pavimento, un cubo e una luce; il cubo si muove con WASD.

Cosa devi saper fare alla fine: creare una scena, aggiungere nodi, attaccare uno script C#, avviare il gioco.

## Settimana 2 — Il gioco in 3D (~10 h)

1. **Tutorial ufficiale "Your first 3D game"**, rifatto in C# invece che in GDScript.
   Insegna `CharacterBody3D`, telecamera, collisioni, input e salto: la base del movimento del gatto.
2. **Esercizio**: una capsula che corre e salta su un pavimento con qualche cubo, con una
   telecamera che la segue da dietro. Provarla anche col gamepad.

Cosa devi saper fare alla fine: muovere un personaggio in 3D con tastiera e gamepad.

## Settimana 3 — Costruire una stanza (~10 h)

1. **Pezzi del livello nell'editor**: forme base (`MeshInstance3D` con box, cilindro, prisma) e
   **CSG** (unione e sottrazione di solidi) per fare un blocco di rovina, un gradino, una colonna,
   una porta ad arco.
2. **Materiali papercraft**: un `StandardMaterial3D` a colore pieno per pezzo, con l'ombreggiatura
   piatta per far vedere le sfaccettature.
3. **GridMap**: trasformare i pezzi in una tavolozza (`MeshLibrary`) e dipingere una stanza di
   blocchi da 1 m nella griglia, con collisioni.
4. **Atmosfera di base**: `WorldEnvironment` con nebbia, bagliore (glow) e luce ambiente;
   una luce direzionale e una luce puntiforme con ombre, come una torcia.
5. **Esercizio finale**: la capsula della settimana 2 dentro la stanza di rovine della settimana 3,
   in penombra, con una torcia accesa.

Cosa devi saper fare alla fine: costruire una piccola stanza giocabile e darle un'atmosfera.

## Cosa faccio io in questa fase

- Preparo il progetto Godot e la sua struttura di cartelle.
- Rispondo ai dubbi e correggo gli esercizi: se qualcosa non va, mandami uno screenshot o il file.
- Scrivo per te gli script C# di partenza, che puoi leggere e modificare per capirli.
- In parallelo inizio il **generatore del gatto papercraft** in C#, così alla fine della fase
  possiamo metterlo nella stanza al posto della capsula.

## Cosa NON studiare adesso

Blender, texture, GDScript, animazione con `AnimationPlayer`/`AnimationTree`, multiplayer, 2D,
interfacce complesse, ottimizzazione. Arriveranno, se servono, più avanti.
