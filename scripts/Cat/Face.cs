using System;
using System.Collections.Generic;
using System.Text.Json;
using Godot;

namespace Taken.Cat;

/// <summary>
/// The numbers that shape the kitten's head, tuned by eye with the viewer's sliders and kept in
/// <c>cat_face.json</c> at the project root. Centimetres, relative to the head's centre; the face
/// looks along +Z.
/// </summary>
public sealed class Face
{
    /// <summary>One slider. <c>Body</c>: it shapes the sculpted body, which takes a moment to rebuild.
    /// <c>Pose</c>: it bends the sitting pose. <c>Trot</c>: it shapes the trot, live.</summary>
    public readonly record struct Setting(string Key, string Label, float Min, float Max, float Default,
        bool Body = false, bool Pose = false, bool Trot = false, bool Lick = false, bool Leap = false, bool Run = false,
        bool Curl = false, bool Jump = false, bool About = false, bool Fur = false,
        bool Whisker = false, bool Colour = false,
        bool Muzzle = false);

    public static readonly Setting[] Settings =
    [
        new("headWidth", "Testa: larghezza (occhi)", 3.5f, 6.5f, 4.22f),
        new("crownWidth", "Testa: larghezza in cima", 1.5f, 5.0f, 3.2f),
        new("crownHeight", "Testa: altezza cranio", 2.5f, 5.5f, 4.0f),
        new("chinDrop", "Testa: altezza mento", 2.5f, 5.5f, 3.6f),
        new("chinWidth", "Mento: larghezza", 0.6f, 3.5f, 1.6f),
        new("jawWidth", "Mascella: larghezza", 1.5f, 5.5f, 3.4f),
        new("faceDepth", "Viso: sporgenza", 1.5f, 4.5f, 2.8f),
        new("backDepth", "Nuca: profondità", 2.0f, 5.0f, 3.4f),
        new("eyeSpacing", "Occhi: distanza", 1.0f, 3.2f, 2.0f),
        new("eyeHeight", "Occhi: altezza", -1.5f, 1.5f, -0.2f),
        new("eyeWidth", "Occhi: larghezza", 0.3f, 1.2f, 0.56f),
        new("eyeTall", "Occhi: altezza ovale", 0.4f, 1.6f, 0.85f),
        new("noseHeight", "Naso: altezza", -2.5f, 0.0f, -1.05f),
        new("noseSize", "Naso: grandezza", 0.2f, 0.9f, 0.47f, Muzzle: true),
        new("noseDepth", "Naso: imbottito, quanto sporge (cm)", 0f, 0.6f, 0.18f, Muzzle: true),
        new("noseRound", "Naso: angoli arrotondati", 0f, 1f, 0.76f, Muzzle: true),
        new("noseTop", "Naso: lato in alto, largo e diritto", 0f, 1f, 0f),
        new("noseNostril", "Naso: narici (0 senza)", 0f, 1f, 0f),
        new("noseColorR", "Naso: colore", 0f, 1f, 0.035f, Colour: true, Muzzle: true),
        new("noseColorG", "Naso: colore", 0f, 1f, 0.035f, Colour: true, Muzzle: true),
        new("noseColorB", "Naso: colore", 0f, 1f, 0.035f, Colour: true, Muzzle: true),
        new("padSize", "Cuscinetti: larghezza (cm, 0 senza)", 0f, 1.2f, 0f),
        new("padTall", "Cuscinetti: altezza (cm)", 0.1f, 1f, 0.42f),
        new("padPuff", "Cuscinetti: gonfi (cm)", 0f, 0.8f, 0.3f),
        new("padSpread", "Cuscinetti: distanza dal centro (cm)", 0f, 1f, 0.42f),
        new("padDrop", "Cuscinetti: sotto la punta del naso (cm)", -0.3f, 1f, 0.2f),
        new("chinSize", "Mento: grandezza (cm, 0 senza)", 0f, 1f, 0f),
        new("chinGap", "Mento: sotto i cuscinetti (cm)", -0.3f, 1f, 0.12f),
        new("mouthShade", "Bocca: ombra, quanto scura (0 nessuna)", 0f, 1f, 1f, Muzzle: true),
        new("mouthDrop", "Bocca: ombra, sotto la punta del naso (cm)", -0.5f, 1.5f, 0.51f, Muzzle: true),
        new("mouthWidth", "Bocca: ombra, larghezza (cm)", 0.1f, 4f, 2f, Muzzle: true),
        new("mouthTall", "Bocca: ombra, altezza (cm)", 0.1f, 1.5f, 0.5f, Muzzle: true),
        new("muzzle", "Muso: sporgenza", 0.0f, 1.5f, 0.45f),
        new("muzzleWidth", "Muso: larghezza", 0.6f, 2.5f, 1.2f),
        new("earSize", "Orecchie: grandezza", 2.0f, 6.0f, 3.3f),
        new("earSpread", "Orecchie: distanza", 1.5f, 5.5f, 3.3f),
        new("earTilt", "Orecchie: inclinazione", -0.5f, 1.0f, 0.25f),
        new("earBase", "Orecchie: base", 1.5f, 4.5f, 3.3f),
        new("earHeight", "Orecchie: altezza della base", -2.5f, 2.5f, 0f),
        new("earForward", "Orecchie: avanti / indietro", -2.5f, 3f, 0.7f),
        new("earSlope", "Orecchie: pendenza della base", 0f, 1.5f, 0.6f),
        new("earDepth", "Orecchie: spessore (davanti-dietro)", 0.8f, 4f, 2.3f),
        new("earBackHeight", "Orecchie: altezza del retro", -2.5f, 2.5f, 0f),
        new("earBackOut", "Orecchie: retro in fuori", -1.5f, 1.5f, 0.1f),
        new("earLean", "Orecchie: punta avanti / indietro", -2.5f, 2.5f, 0f),
        new("earTwist", "Orecchie: rotazione verso l'esterno", -45f, 45f, 0f),
        new("earSink", "Orecchie: affondamento in giù", 0f, 3f, 1.3f),
        new("earSinkIn", "Orecchie: affondamento verso dentro", -1f, 2f, 0.25f),
        new("earRim", "Orecchie: bordo della cavità", 0.05f, 0.45f, 0.22f),
        new("earHollow", "Orecchie: profondità della cavità", 0.1f, 0.9f, 0.55f),
        new("rumpSize", "Sedere: grandezza", 0.7f, 1.4f, 1f, true),
        new("bellyWidth", "Pancino: larghezza", 0.7f, 1.5f, 1f, true),
        new("bellyHeight", "Pancino: altezza", 0.7f, 1.4f, 1f, true),
        new("bellyLength", "Pancino: lunghezza", 0.7f, 1.4f, 1f, true),
        new("bellyDrop", "Pancino: quanto scende", -1.5f, 2f, 0f, true),
        new("chestWidth", "Petto: larghezza", 0.7f, 1.5f, 1f, true),
        new("chestDrop", "Petto: quanto scende", -1.5f, 2f, 0f, true),
        new("armThick", "Zampe davanti: spessore in alto", 0.6f, 1.5f, 1f, true),
        new("armAnkle", "Zampe davanti: spessore caviglia", 0.6f, 1.6f, 1f, true),
        new("armSpread", "Zampe davanti: distanza", -0.8f, 1f, 0f, true),
        new("handSize", "Zampette davanti: grandezza", 0.6f, 1.6f, 1f, true),
        new("handLength", "Zampette davanti: lunghezza", -0.8f, 1.5f, 0f, true),
        new("thighSize", "Cosce: grandezza", 0.7f, 1.5f, 1f, true),
        new("shinThick", "Zampe dietro: spessore", 0.6f, 1.5f, 1f, true),
        new("legSpread", "Zampe dietro: distanza", -0.8f, 1f, 0f, true),
        new("footSize", "Zampette dietro: grandezza", 0.6f, 1.6f, 1f, true),
        new("footLength", "Zampette dietro: lunghezza", -0.8f, 1.5f, 0f, true),

        new("sitLean", "Schiena: inclinazione in avanti", -25f, 25f, -1.69f, Pose: true),
        new("sitCurve", "Schiena: curva", -25f, 35f, 0f, Pose: true),
        new("sitHeight", "Corpo: altezza da terra", -1.5f, 2f, -1.13f, Pose: true),
        new("sitBelly", "Pancino: quanto rientra", 0f, 3.5f, 1.86f, Pose: true),
        new("sitNeck", "Collo: in avanti", -30f, 30f, -0.81f, Pose: true),
        new("sitNape", "Nuca: rientra (testa ferma)", -10f, 60f, 45f, Pose: true),
        new("sitHead", "Testa: guarda in su", -30f, 45f, 10.8f, Pose: true),
        new("sitShoulderUp", "Spalle: altezza", -3f, 2f, -2f, Pose: true),
        new("sitShoulderForward", "Spalle: avanti", -2f, 2f, -1.27f, Pose: true),
        new("sitElbow", "Gomito: piega", -0.5f, 2.5f, 0.46f, Pose: true),
        new("sitPawForward", "Zampette davanti: avanti", -2f, 2.5f, -0.48f, Pose: true),
        new("sitArmOut", "Zampe davanti: apertura", -20f, 25f, -10f, Pose: true),
        new("sitKneeUp", "Ginocchio: altezza", -2f, 2f, -1f, Pose: true),
        new("sitKneeForward", "Ginocchio: avanti", -2f, 2f, 0.3f, Pose: true),
        new("sitKneeOut", "Zampe dietro: apertura", -15f, 35f, 12.53f, Pose: true),
        new("sitFootForward", "Zampette dietro: avanti", -2f, 2.5f, 0.5f, Pose: true),
        new("sitFootOut", "Zampette dietro: distanza", -35f, 25f, -5.61f, Pose: true),
        new("sitToesOut", "Zampette dietro: punta in fuori", -20f, 45f, 2.84f, Pose: true),
        new("sitTailForward", "Coda: attacco in avanti", -1f, 2f, -0.66f, Pose: true),
        new("sitTailCurl", "Coda: quanto gira intorno", 0f, 1.4f, 1f, Pose: true),
        new("sitTailTip", "Coda: punta sollevata", 0f, 70f, 0f, Pose: true),
        new("curlDown", "Corpo: quanto si abbassa (cm)", 1.5f, 4f, 3.03f, Curl: true),
        new("curlRump", "Sedere: girato (gradi)", -60f, 20f, -6f, Curl: true),
        new("curlBody", "Petto: si curva verso il sedere (gradi)", 0f, 90f, 38.91f, Curl: true),
        new("curlRoll", "Corpo: sdraiato sul fianco (gradi)", -10f, 40f, 5.54f, Curl: true),
        new("curlNeckDown", "Collo: giù (gradi)", 0f, 130f, 104.79f, Curl: true),
        new("curlNeckTurn", "Collo: girato (gradi)", -20f, 120f, 100.13f, Curl: true),
        new("curlHeadLift", "Testa: muso giù (gradi)", -30f, 60f, 31.42f, Curl: true),
        new("curlHeadTurn", "Testa: girata verso il fianco (gradi)", -30f, 120f, 89.6f, Curl: true),
        new("curlHeadTilt", "Testa: inclinata (gradi)", -60f, 60f, 39.33f, Curl: true),
        new("curlRumpDown", "Sedere: si appoggia a terra (gradi)", -10f, 40f, 14.16f, Curl: true),
        new("curlShoulderDown", "Spalle: più in basso (cm)", -1f, 2f, 0.03f, Curl: true),
        new("curlElbow", "Zampe davanti: gomito indietro (gradi)", -10f, 70f, -4.87f, Curl: true),
        new("curlForearm", "Zampe davanti: avambraccio in avanti (gradi)", 40f, 110f, 81.62f, Curl: true),
        new("curlPawIn", "Zampe davanti: verso il centro (gradi)", -10f, 30f, 9.87f, Curl: true),
        new("curlPawTilt", "Zampe davanti: punta della zampa giù (gradi)", -30f, 40f, 6.19f, Curl: true),
        new("curlTailWrap", "Coda: quanto avvolge (volte)", 0f, 1.6f, 0.97f, Curl: true),
        new("curlTailDown", "Coda: quanto scende a terra (volte)", 0f, 1.6f, 0.98f, Curl: true),
        new("curlBelly", "Pancino: scende a terra (cm)", -2f, 3f, -0.05f, Curl: true),
        new("curlSeat", "Sedere: riempie il vuoto sotto (cm)", -1f, 3f, -0.81f, Curl: true),
        new("curlRumpSize", "Sedere: più grande (volte)", 1f, 1.6f, 1.4f, Curl: true),
        new("jumpCrouch", "Si raccoglie prima di saltare (cm)", 0f, 4f, 2.6f, Jump: true),
        new("jumpNoseUp", "Muso in su allo stacco (gradi)", 0f, 60f, 32f, Jump: true),
        new("jumpReach", "Zampe davanti: si allungano verso il bordo (cm)", 0f, 6f, 2.5f, Jump: true),
        new("jumpTrail", "Zampe dietro: si allungano indietro (cm)", 0f, 6f, 3f, Jump: true),
        new("jumpTuck", "Zampe raccolte in volo (cm)", 0f, 5f, 2.5f, Jump: true),
        new("jumpLand", "Atterraggio: quanto ammortizza (cm)", 0f, 4f, 0.64f, Jump: true),
        new("jumpTakeoff", "Stacco da fermo: distanza dal muro (cm)", 10f, 50f, 22f, Jump: true),
        new("jumpHang", "Arriva a pelo: corpo sotto il bordo in cima al salto (cm)", 0f, 20f, 12.1f, Jump: true),
        new("jumpHangGap", "Arriva a pelo: corpo dalla parete (cm)", 0f, 8f, 2f, Jump: true),
        new("jumpHangPitch", "Appeso al bordo: muso in su (gradi)", 20f, 85f, 47.23f, Jump: true),
        new("dropSpeed", "Scende: quanto è svelto (volte)", 0.8f, 3f, 1.8f, Jump: true),
        new("dropLean", "Scende: muso giù sporgendosi (°)", 10f, 80f, 60f, Jump: true),
        new("dropWall", "Scende: zampe davanti sotto il bordo (cm)", 0f, 9f, 6f, Jump: true),
        new("dropLeanTime", "Scende: durata dello sporgersi (s)", 0.2f, 1f, 0.3f, Jump: true),
        new("dropHold", "Scende: equilibrio sul bordo (s)", 0f, 1f, 0f, Jump: true),
        new("dropSteep", "Scende: corpo in volo, muso giù (°)", 20f, 88f, 67.55f, Jump: true),
        new("dropOut", "Scende: slancio in avanti (cm/s)", 20f, 120f, 37.23f, Jump: true),
        new("jumpHaulTime", "Si tira su: durata (s)", 0.3f, 1.5f, 0.57f, Jump: true),
        new("jumpHaulHead", "Si tira su: testa giù nello sforzo (cm)", 0f, 8f, 5f, Jump: true),
        new("runStop", "Lasciando i comandi: frena in (s)", 0.3f, 3f, 1.2f, Run: true),
        new("aboutBrake", "Di corsa: frena prima di girarsi (s)", 0.2f, 2f, 0.7f, About: true),
        new("aboutSwing", "Durata del giro (s)", 0.2f, 1.6f, 1.17f, About: true),
        new("aboutDelay", "Sedere: parte in ritardo (quota del giro)", 0f, 0.5f, 0.16f, About: true),
        new("aboutCurve", "Corpo: piegato a C (quota del ritardo)", 0f, 1.5f, 0.99f, About: true),
        new("aboutLead", "Testa: anticipa il giro (gradi)", 0f, 80f, 42f, About: true),
        new("aboutLean", "Corpo: inclinato nella curva (gradi)", 0f, 20f, 6f, About: true),
        new("aboutTail", "Coda: spazza (gradi, alla base)", 0f, 40f, 18.38f, About: true),
        new("furLength", "Pelo: lunghezza (cm, 0 senza pelo)", 0f, 1.5f, 0.94f, Fur: true),
        new("furShells", "Pelo: strati (più strati, più morbido)", 2f, 40f, 18f, Fur: true),
        new("furDensity", "Pelo: ciuffi per cm", 2f, 40f, 13.42f, Fur: true),
        new("furThick", "Pelo: spessore dei ciuffi alla radice", 0.1f, 1.5f, 0.68f, Fur: true),
        new("furTaper", "Pelo: si assottiglia verso la punta", 0f, 1f, 0f, Fur: true),
        new("furUneven", "Pelo: lunghezze diverse", 0f, 1f, 1f, Fur: true),
        new("furRoot", "Pelo: luce alla radice (scuro 0, chiaro 1)", 0f, 1f, 0f, Fur: true),
        new("furTip", "Pelo: punte più chiare", 0f, 0.5f, 0.25f, Fur: true),
        new("furDroop", "Pelo: piega verso il basso", 0f, 1.5f, 0.43f, Fur: true),
        new("furBack", "Pelo: pettinato all'indietro", 0f, 1.5f, 0.52f, Fur: true),
        new("furColorR", "Pelo: colore", 0f, 1f, 0.875f, Fur: true, Colour: true),
        new("furColorG", "Pelo: colore", 0f, 1f, 0.692f, Fur: true, Colour: true),
        new("furColorB", "Pelo: colore", 0f, 1f, 0.133f, Fur: true, Colour: true),
        new("patchCover", "Chiazze: quanta parte coprono (0 nessuna)", 0f, 1f, 0.46f, Fur: true),
        new("patchSize", "Chiazze: grandezza (cm)", 0.5f, 15f, 6.72f, Fur: true),
        new("patchSoft", "Chiazze: bordo sfumato", 0f, 1f, 0.37f, Fur: true),
        new("patchDetail", "Chiazze: bordo frastagliato", 0f, 1f, 0.74f, Fur: true),
        new("patchSeed", "Chiazze: disposizione (cambia dove cadono)", 0f, 100f, 51.35f, Fur: true),
        new("patchColorR", "Chiazze: colore", 0f, 1f, 0.926f, Fur: true, Colour: true),
        new("patchColorG", "Chiazze: colore", 0f, 1f, 0.91f, Fur: true, Colour: true),
        new("patchColorB", "Chiazze: colore", 0f, 1f, 0.893f, Fur: true, Colour: true),
        new("furFaceLength", "Viso: lunghezza del pelo (cm, 0 senza)", 0f, 1.5f, 0.23f, Fur: true),
        new("furFaceDensity", "Viso: ciuffi per cm", 2f, 40f, 9.06f, Fur: true),
        new("furFaceThick", "Viso: spessore dei ciuffi", 0.1f, 1.5f, 1.07f, Fur: true),
        new("furFaceUneven", "Viso: lunghezze diverse", 0f, 1f, 0.82f, Fur: true),
        new("furFaceDroop", "Viso: piega verso il basso", 0f, 1.5f, 0.57f, Fur: true),
        new("furFaceBack", "Viso: pettinato all'indietro", 0f, 1.5f, 0.27f, Fur: true),
        new("furNoseShort", "Viso: pelo attorno al naso (quota della lunghezza)", 0f, 1f, 0.3f, Fur: true),
        new("furPadShort", "Viso: pelo su cuscinetti e mento (quota della lunghezza)", 0f, 1f, 0.3f, Fur: true),
        new("furClear", "Viso: spazio libero attorno agli occhi (cm)", 0f, 1f, 0.12f, Fur: true),
        new("whiskerCount", "Baffi: quanti per lato (0 senza)", 0f, 6f, 3f, Fur: true, Whisker: true),
        new("whiskerLength", "Baffi: lunghezza (cm)", 0.5f, 8f, 3.5f, Fur: true, Whisker: true),
        new("whiskerWidth", "Baffi: spessore (cm)", 0.01f, 0.3f, 0.06f, Fur: true, Whisker: true),
        new("whiskerSpread", "Baffi: a ventaglio (gradi tra l'uno e l'altro)", 0f, 30f, 12f, Fur: true, Whisker: true),
        new("whiskerForward", "Baffi: verso avanti (gradi; 0 di lato)", -30f, 70f, 20f, Fur: true, Whisker: true),
        new("whiskerDroop", "Baffi: curva in giù (cm)", 0f, 2f, 0.5f, Fur: true, Whisker: true),
        new("whiskerSide", "Baffi: radice, di lato dal naso (cm)", 0f, 2f, 0.7f, Fur: true, Whisker: true),
        new("whiskerDown", "Baffi: radice, sotto il naso (cm)", -1f, 1.5f, 0.3f, Fur: true, Whisker: true),
        new("whiskerColorR", "Baffi: colore", 0f, 1f, 0.3f, Fur: true, Colour: true),
        new("whiskerColorG", "Baffi: colore", 0f, 1f, 0.3f, Fur: true, Colour: true),
        new("whiskerColorB", "Baffi: colore", 0f, 1f, 0.3f, Fur: true, Colour: true),
        new("aboutLow", "Corpo: si abbassa girando (cm)", 0f, 2.5f, 0.8f, About: true),
        new("aboutLift", "Passi: quanto alza le zampe (cm)", 0f, 2.5f, 1f, About: true),
        new("aboutOffset", "Giro: largo, non sul posto (cm)", 0f, 20f, 5.5f, About: true),
        new("aboutSlide", "Sbandata: durata (s, di corsa)", 0f, 0.5f, 0.17f, About: true),
        new("aboutSkidLow", "Sbandata: si abbassa (cm)", 0f, 3f, 1.6f, About: true),
        new("aboutSkidNose", "Sbandata: muso su (gradi)", 0f, 20f, 7f, About: true),
        new("aboutBrace", "Sbandata: zampe davanti puntate avanti (cm)", 0f, 5f, 3.2f, About: true),

        new("trotRate", "Passi al secondo (cicli)", 1.5f, 3.5f, 2.47f, Trot: true),
        new("trotDuty", "Tempo a terra di ogni zampa", 0.3f, 0.65f, 0.3f, Trot: true),
        new("trotDelay", "Diagonale: anteriore in ritardo", -0.12f, 0.12f, -0.05f, Trot: true),
        new("trotSweep", "Lunghezza del passo", 1.5f, 5.5f, 4.23f, Trot: true),
        new("trotLift", "Altezza delle zampe in aria", 0.4f, 2.6f, 1.67f, Trot: true),
        new("trotCrouch", "Corpo: quanto più basso", 0f, 1.2f, 0.45f, Trot: true),
        new("trotBob", "Corpo: molleggio su e giù", 0f, 0.7f, 0.22f, Trot: true),
        new("trotSway", "Corpo: dondolio di lato", 0f, 0.5f, 0.23f, Trot: true),
        new("trotTwist", "Spalle e anche: rotazione", 0f, 18f, 12f, Trot: true),
        new("trotTip", "Anche: si abbassano dal lato in aria", 0f, 7f, 3f, Trot: true),
        new("trotScapula", "Scapole: salgono sulla schiena", 0f, 0.8f, 0.35f, Trot: true),
        new("trotHike", "Anche: salgono a ogni passo", 0f, 0.6f, 0.21f, Trot: true),
        new("trotNeck", "Collo: più basso", -6f, 18f, 9.57f, Trot: true),
        new("trotNod", "Testa: cenno a ogni passo", 0f, 9f, 0f, Trot: true),
        new("trotRoll", "Zampette: quanto si piegano in aria", 5f, 70f, 15.68f, Trot: true),
        new("trotBounce", "Coda: rimbalzo", 0f, 14f, 0f, Trot: true),
        new("trotTailSwing", "Coda: oscilla di lato", 0f, 16f, 4.54f, Trot: true),

        new("runRate", "Falcate al secondo", 2f, 5f, 3.6f, Run: true),
        new("runDuty", "Tempo a terra di ogni zampa (quota del passo)", 0.15f, 0.4f, 0.2f, Run: true),
        new("runSweep", "Lunghezza dell'appoggio (cm)", 3f, 8f, 5f, Run: true),
        new("runFrontGap", "Zampe davanti: la seconda tocca dopo la prima (quota del passo)", 0f, 0.25f, 0.2f, Run: true),
        new("runLeadReach", "Zampa davanti destra: si allunga di più (cm)", 0f, 1.5f, 0.79f, Run: true),
        new("runLeadLift", "Zampa davanti destra: si alza di più (cm)", 0f, 1f, 0.57f, Run: true),
        new("runHindGap", "Zampe dietro: la seconda tocca dopo la prima (quota del passo)", 0f, 0.25f, 0.16f, Run: true),
        new("runHindReach", "Zampa dietro destra: si allunga di più (cm)", 0f, 1.5f, 0.6f, Run: true),
        new("runHindLift", "Zampa dietro destra: si alza di più (cm)", 0f, 1f, 0.4f, Run: true),
        new("leapHeight", "Altezza (cm)", 2f, 20f, 5.95f, Leap: true),
        new("leapCrouch", "Prima dello stacco: quanto si raccoglie (cm)", 0f, 4f, 2.54f, Leap: true),
        new("leapPitch", "Corpo: su col muso, poi giù (gradi)", 0f, 40f, 25f, Leap: true),
        new("leapLand", "Atterraggio: quanto ammortizza (cm)", 0f, 3f, 1.57f, Leap: true),
        new("leapHead", "Testa: resta dritta (quota)", 0f, 1f, 0.53f, Leap: true),
        new("leapFront", "Zampe davanti: si allungano verso l'atterraggio (cm)", 0f, 2f, 2f, Leap: true),
        new("leapHind", "Zampe dietro: si allungano indietro (cm)", 0f, 3f, 2.79f, Leap: true),
        new("leapTuck", "Zampe: raccolte in aria (cm)", 0f, 3f, 0.64f, Leap: true),
        new("leapTail", "Coda: si alza (gradi)", -10f, 30f, 23.79f, Leap: true),

        new("lickPawSide", "Zampa: di lato (+ verso la sua sinistra)", -2f, 2f, -0.56f, Lick: true),
        new("lickPawUp", "Zampa: altezza rispetto alla bocca", -2f, 2.5f, -0.04f, Lick: true),
        new("lickPawAhead", "Zampa: distanza davanti alla bocca", -0.5f, 3f, 0.04f, Lick: true),
        new("lickPawBend", "Zampa: piega del polso", 0f, 150f, 0f, Lick: true),
        new("lickPawTurn", "Zampa: girata verso il muso", -45f, 60f, -16.62f, Lick: true),
        new("lickHeadDown", "Testa: quanto si china", -10f, 40f, 22.1f, Lick: true),
        new("lickHeadTurn", "Testa: girata verso la zampa", -10f, 45f, 14f, Lick: true),
        new("lickHeadTilt", "Testa: inclinata di lato", -45f, 25f, -25f, Lick: true),
        new("lickNeck", "Collo: in avanti", -10f, 25f, 16.96f, Lick: true),
        new("lickLean", "Corpo: si piega di lato", -16f, 8f, -8f, Lick: true),
        new("lickStroke", "Leccate: ampiezza (testa)", 0f, 16f, 6f, Lick: true),
        new("lickPawRub", "Zampa: strofina su e giù (cm)", 0f, 1.5f, 0.4f, Lick: true),
        new("lickPawShift", "Zampa: sfasamento dalla testa (gradi)", 0f, 360f, 150f, Lick: true),
        new("lickRate", "Leccate al secondo", 0.5f, 6f, 1.37f, Lick: true),
        new("lickLength", "Leccate: quanto durano (secondi)", 0.5f, 6f, 2.6f, Lick: true),
        new("lickRaise", "Zampa alla bocca: quanto ci mette (secondi)", 0.3f, 1.5f, 0.49f, Lick: true),
        new("lickEyes", "Occhi: quanto chiusi", 0f, 1f, 0.75f, Lick: true),
    ];

    private readonly Dictionary<string, float> _values = [];

    public float this[string key]
    {
        get => _values.TryGetValue(key, out var v) ? v : Default(key);
        set => _values[key] = value;
    }

    private static float Default(string key)
    {
        foreach (var s in Settings) if (s.Key == key) return s.Default;
        throw new KeyNotFoundException(key);
    }

    public static string FilePath => ProjectSettings.GlobalizePath("res://cat_face.json");

    public static Face Load()
    {
        var face = new Face();
        if (!System.IO.File.Exists(FilePath)) return face;
        var saved = JsonSerializer.Deserialize<Dictionary<string, float>>(System.IO.File.ReadAllText(FilePath));
        if (saved is null) return face;
        foreach (var s in Settings)
            if (saved.TryGetValue(s.Key, out var v)) face[s.Key] = v;
        return face;
    }

    public void Save()
    {
        var all = new SortedDictionary<string, float>();
        foreach (var s in Settings) all[s.Key] = MathF.Round(this[s.Key], 3);
        System.IO.File.WriteAllText(FilePath, JsonSerializer.Serialize(all, new JsonSerializerOptions { WriteIndented = true }));
    }

    /// <summary>A snapshot, safe to read on another thread while the sliders keep changing this one.</summary>
    public Face Copy()
    {
        var copy = new Face();
        foreach (var (key, value) in _values) copy._values[key] = value;
        return copy;
    }

    /// <summary>Back to the defaults, for the settings chosen.</summary>
    public void Reset(Func<Setting, bool> which)
    {
        foreach (var s in Settings) if (which(s)) _values.Remove(s.Key);
    }
}
