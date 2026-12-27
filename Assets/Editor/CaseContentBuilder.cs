using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ArtOfDeduction.EditorTools
{
    /// <summary>Writes the text of Case 001 into ScriptableObjects.</summary>
    public static class CaseContentBuilder
    {
        const string Folder = "Assets/ScriptableObjects/";

        static T Asset<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            ProjectBuilder.EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        static EvidenceData Evidence(string id, string model, string name, string found, Vector3 view, string description, string inspection, params string[] details)
        {
            var e = Asset<EvidenceData>(Folder + "Evidence/Evidence_" + id + ".asset");
            e.id = id;
            e.displayName = name;
            e.foundAt = found;
            e.description = description;
            e.inspectionText = inspection;
            e.inspectionRotation = view;
            e.details = new EvidenceData.Detail[details.Length / 2];
            for (int i = 0; i < e.details.Length; i++) e.details[i] = new EvidenceData.Detail { label = details[i * 2], text = details[i * 2 + 1] };
            e.inspectionModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Ev_" + model + ".fbx");
            e.thumbnail = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UI/Thumbnails/Thumb_" + model + ".png");
            EditorUtility.SetDirty(e);
            return e;
        }

        static SuspectData.Question Q(string prompt, string needs, string note, string flag, string response) =>
            new SuspectData.Question { prompt = prompt, requiredEvidence = needs, notebookLine = note, setsFlag = flag, response = response };

        static CaseDatabase.NearMiss Miss(string a, string b, string text) => new CaseDatabase.NearMiss { first = a, second = b, text = text };
        static CaseDatabase.Option Opt(string id, string text, string why) => new CaseDatabase.Option { id = id, text = text, whyNot = why };

        public static CaseDatabase Build()
        {
            var flat = new Vector3(90f, 0f, 180f);
            var front = new Vector3(0f, 180f, 0f);

            var statement = Evidence("statement", "Statement", "Witness statement", "Hall table", flat,
                "The constable's copy of what Thomas Reed told the police.",
                "Reed heard the study clock strike eleven. He then saw Arthur Vale call good night through the study door and leave by the front. The telegraph office register has Vale signing in at a quarter past.",
                "Reed's account", "He counted eleven strokes. He heard Vale say good night. He does not say he heard an answer.",
                "Constable's note", "Fifteen minutes on foot, and Vale signed in at 11:15. It fits very neatly.");

            var watch = Evidence("watch", "Watch", "Stopped pocket watch", "Study floor, near the desk", flat,
                "Edward Blackwood's watch, with its glass broken.",
                "It fell hard enough to crack the crystal and stop the movement.",
                "The hands", "They stopped at two minutes past ten.",
                "The mainspring", "Still tightly wound. The watch did not run down. The blow stopped it.",
                "The case", "Engraved inside: E.B., set daily. A man who trusted his own time.");

            var letter = Evidence("letter", "Letter", "Torn letter", "Study hearth", flat,
                "The upper half of a letter in Blackwood's hand. Someone tried to burn it.",
                "He writes to Elena that Folio 27 has gone from his archive and that only two people hold a key. He meant to settle the matter at ten that night.",
                "The tear", "Torn across by hand, then thrown at the fire. The lower half is missing.",
                "The wording", "He writes of \"the man who keeps\" his accounts, but gives no name in this half.");

            var cup = Evidence("cup", "Cup", "Half-finished coffee", "Study desk", new Vector3(35f, 180f, 0f),
                "A cup of black coffee, cold, a little under half drunk.",
                "It stands on the visitor's side of the desk blotter, as though it had been brought in and set down for him.",
                "The surface", "A thin white film clings to the china where the coffee has dried.",
                "The smell", "Bitter under the coffee. Chloral, or something like it. Enough to put a man to sleep.");

            var latch = Evidence("latch", "Latch", "Damaged window latch", "Study window", front,
                "The brass latch the police believe an intruder forced.",
                "The catch has snapped and the plate is badly scored.",
                "The scratches", "Every mark runs outward from the room side. The tool was used from inside the study.",
                "The sill", "Dry, and clean. It rained all night. Nobody climbed in over this.");

            var record = Evidence("record", "Register", "Missing document record", "Archive table", flat,
                "The archive register, open at November.",
                "Every folio has been signed out and returned by Blackwood, except one. Folio 27 went out on the twelfth and never came back.",
                "The signature", "Hidden under a heavy blot of violet ink.",
                "The other entries", "All in Blackwood's blue-black ink. Whoever took Folio 27 used a different pen.");

            var ink = Evidence("ink", "Ink", "Violet thumbprint", "Archive table", flat,
                "A blotter with one clear thumbprint in violet ink.",
                "The print is fresh. Someone pressed the page flat while the blot on the register was still wet.",
                "The colour", "Aniline violet, the copying ink sold for telegraph forms. Blackwood wrote in blue-black.",
                "The print", "A man's right thumb, with a small scar across it.");

            var photo = Evidence("photo", "Photo", "Photograph of the study", "Archive cabinet drawer", flat,
                "Blackwood beside the study clock, taken on the night he disappeared.",
                "He had the portrait made for the society's yearbook. The print was put away in the archive the same evening.",
                "The clock", "The study clock shows nine exactly.",
                "The back", "In pencil: \"14 November. Exposed at nine by Mr. Blackwood's own watch.\" So at nine, watch and clock agreed.");

            var d1 = Deduction("timeline", "Timeline inconsistency", watch, statement,
                "When did it really happen?",
                "The watch was smashed at 10:02 with its spring still wound. Reed says Vale left at eleven, with Blackwood still in the study. They cannot both be right. Either the watch was wrong, or the clock Reed counted was.",
                "");
            var d2 = Deduction("correspondence", "Hidden correspondence", letter, record,
                "What was Blackwood afraid of?",
                "Blackwood knew Folio 27 had been taken, and told Elena he would face the man at ten. The thief had an appointment with him at the very time the watch stopped.",
                "");
            var d3 = Deduction("missing_hour", "The missing hour", photo, watch,
                "What is wrong with the study clock?",
                "At nine, the clock and the watch agreed. By 10:02 the watch was broken, and the clock had already struck eleven. Someone in this room moved the hands forward an hour. Vale left at ten, not eleven, and an hour of his night is missing.",
                "The clock was right at nine. That only matters once you know the hour is in doubt, and why anyone would want it to be. Settle the other two questions first.");
            d3.requires = new[] { d1, d2 };
            EditorUtility.SetDirty(d3);

            var thomas = Asset<SuspectData>(Folder + "Dialogue/Suspect_thomas.asset");
            thomas.id = "thomas";
            thomas.displayName = "Thomas Reed";
            thomas.role = "caretaker";
            thomas.background = "Has kept Blackwood House for twenty-six years. Knows every lock in it.";
            thomas.introduction = "You'll be the detective. Reed, sir. I look after the house.\n\nThe constable has it all written down, there on the table. The clock struck eleven, Mr. Vale went home, and I locked up. By morning the window was broken and the master was gone.";
            thomas.returnGreeting = "Found something, sir? I've touched nothing. The study is just as it was.";
            thomas.statement = "It was eleven when Mr. Vale left. I counted the strokes.";
            thomas.questions = new[]
            {
                Q("Tell me about last night.", "", "Vale and Elena Cross were the only visitors. Elena arrived today.", "",
                  "Quiet, sir. A photographer came at nine and was gone by a quarter past. After that there was only Mr. Vale, in the study with the master.\n\nMiss Cross came down this afternoon, when she heard. She's in the study now. Mr. Vale is putting the archive in order."),
                Q("May I see the archive?", "letter", "Reed gave you the archive key. The door is across the hall from the study.", GameState.FlagArchiveKey,
                  "The archive? It's kept locked. The master has one key and Mr. Vale the other. This is the master's own, off his ring.\n\nIt's the door across from the study. Please bring it back to me, sir."),
                Q("Who made the coffee?", "cup", "Vale carried the coffee in himself and sent Reed away.", "",
                  "I did, sir, but I didn't take it in. Mr. Vale met me at the door and took the tray. He said I should rest my knees.\n\nNine years he's worked here. That was the first time he noticed my knees."),
                Q("Was the study window locked?", "latch", "Reed locked the window at nine. The carpet beneath it was dry in the morning.", "",
                  "I locked it myself at nine, when the rain came on. In the morning it was hanging open. The carpet under it was dry, though. I did think that was odd.")
            };
            thomas.contradictingEvidence = "watch";
            thomas.contradictionResponse = "Two minutes past ten? That's his watch, sir. It was never wrong. He set it by the station every morning.\n\nThere is one thing. I'd got into bed and I heard the night mail go through. It comes by at twenty past ten. I thought it must be running an hour late. It has never once run late.";
            thomas.revelation = "Reed was already in bed when the 10:20 night mail passed. The clock had struck eleven before that.";
            thomas.neutralResponses = new[]
            {
                "I don't see how that changes what I heard, sir. Eleven strokes.",
                "I couldn't tell you about that. I only know what the clock said."
            };
            thomas.afterContradiction = "I keep thinking about that train, sir. I should have said so at once.";
            EditorUtility.SetDirty(thomas);

            var elena = Asset<SuspectData>(Folder + "Dialogue/Suspect_elena.asset");
            elena.id = "elena";
            elena.displayName = "Elena Cross";
            elena.role = "Blackwood's niece";
            elena.background = "Draws machinery for an engineering firm in the city. Quarrelled with her uncle over money a year ago.";
            elena.introduction = "Another one. Forgive me, it has been a long day of questions.\n\nI am Elena Cross. Edward is my mother's brother. We quarrelled last winter, and I am afraid that was the end of it. I came because Reed telephoned.";
            elena.returnGreeting = "Have you learned anything? Please say so, even if it is bad.";
            elena.statement = "My uncle had not written to me in over a year.";
            elena.questions = new[]
            {
                Q("What did you quarrel about?", "", "Elena distrusted the accounts Vale kept. Blackwood took Vale's side.", "",
                  "His accounts. I draw machines for a living, and I know when a column of figures has been made to balance. I told him so. He told me Mr. Vale was the only person who had never asked him for anything."),
                Q("What do you gain if he is gone?", "", "Elena inherits the house. She says she did not want it.", "",
                  "The house, I suppose. You may look at my shoes if you want to know how much I need it. I would rather have the argument back."),
                Q("Do you know this photograph?", "photo", "Blackwood compared his watch with the study clock before every portrait.", "",
                  "That will be the yearbook portrait. He is standing by that awful clock. He always checked it against his watch first and made everyone wait while he did it."),
                Q("Who uses violet ink here?", "ink", "Arthur Vale writes his telegrams in violet copying ink.", "",
                  "Violet? That is copying ink, for telegraph forms. Arthur sends all my uncle's wires. Look at his cuffs. He has never once got it out of them.")
            };
            elena.contradictingEvidence = "letter";
            elena.contradictionResponse = "Where did you find that?\n\nIt was on the hearth when I came in. I read it and I lost my nerve. A letter making peace with me, the night he vanishes, and I inherit. I tore it and threw it at the grate.\n\nI remember the rest. \"If I am not at breakfast, try the old pump-house below the garden. It is the only other lock his key will open.\" I should have told you at once.";
            elena.revelation = "Elena tore the letter out of fear. The missing half names the old pump-house, which the second archive key also opens.";
            elena.neutralResponses = new[]
            {
                "I don't know what you want me to say about that.",
                "That was here before I arrived. I can't help you with it."
            };
            elena.afterContradiction = "The pump-house. Please, whatever you decide, have someone look there tonight.";
            EditorUtility.SetDirty(elena);

            var arthur = Asset<SuspectData>(Folder + "Dialogue/Suspect_arthur.asset");
            arthur.id = "arthur";
            arthur.displayName = "Arthur Vale";
            arthur.role = "Blackwood's assistant";
            arthur.background = "Nine years in the house. Keeps the accounts, winds the clocks, sends the telegrams.";
            arthur.introduction = "Arthur Vale. I manage Mr. Blackwood's affairs. I am only tidying in here. Until tonight I had not been in this room for a month.\n\nI said good night to him at eleven and walked to the telegraph office. They will have told you that already.";
            arthur.returnGreeting = "Detective. Is there something else? I do have a great deal to put in order.";
            arthur.statement = "I had not set foot in the archive for a month. The folios are Mr. Blackwood's own affair.";
            arthur.questions = new[]
            {
                Q("When did you last see him?", "", "Vale says Blackwood was alive and at his desk at eleven.", "",
                  "At eleven. He was at his desk. I wished him good night through the door as the clock finished striking. Reed was standing there. He will tell you the same."),
                Q("Where did you go afterwards?", "", "Vale signed in at the telegraph office at 11:15 and stayed until one.", "",
                  "To the telegraph office. I signed the register at a quarter past eleven and sent wires until one. It is a fifteen minute walk. You are welcome to time it."),
                Q("Where is Folio 27?", "record", "Vale claims Blackwood must have mislaid Folio 27.", "",
                  "Twenty-seven? I couldn't say. Mr. Blackwood was not as careful as he believed. I expect it will turn up in a drawer."),
                Q("Who winds the study clock?", "photo", "Vale is the only one with a key to the study clock.", "",
                  "I do. Every Sunday. It is a delicate movement, and nobody else has the key to the case.\n\nWhy do you ask?")
            };
            arthur.contradictingEvidence = "ink";
            arthur.contradictionResponse = "Ink is ink. Anyone might...\n\nHe looks down at his right thumb, and closes his hand over it.\n\nVery well. I took the folio out on the twelfth. A buyer wanted to read it. I meant to put it back before he noticed. That is a matter for my employer, detective, and it proves nothing about last night.";
            arthur.revelation = "Vale admits he took Folio 27 on the twelfth, for a buyer. He lied about the archive.";
            arthur.neutralResponses = new[]
            {
                "And what is that supposed to tell me?",
                "I am sure it is very interesting. It has nothing to do with me.",
                "You are guessing, detective."
            };
            arthur.afterContradiction = "I have told you about the folio. I left at eleven. That has not changed.";
            EditorUtility.SetDirty(arthur);

            var db = Asset<CaseDatabase>(Folder + "Case_001.asset");
            db.evidence = new[] { statement, watch, letter, cup, latch, record, ink, photo };
            db.deductions = new[] { d1, d2, d3 };
            db.suspects = new[] { thomas, elena, arthur };
            db.nearMisses = new[]
            {
                Miss("photo", "statement", "Close. The photograph shows the clock was right at nine. What shows it was wrong an hour later?"),
                Miss("record", "ink", "The same violet ink is on both. That tells you whose hand to look for, not what Blackwood knew. Ask who writes in violet."),
                Miss("cup", "latch", "An intruder does not pour coffee first. Both suggest there was no intruder, but neither tells you when it happened."),
                Miss("letter", "watch", "Ten o'clock, twice. Interesting. But what was the appointment about?"),
                Miss("letter", "ink", "The letter speaks of a theft. Find the record of what was taken."),
                Miss("latch", "statement", "Reed heard no glass and no struggle. True, but silence proves little."),
                Miss("cup", "statement", "The statement never mentions coffee. Someone should be asked who carried it in."),
                Miss("cup", "watch", "He was drugged, and his watch was broken. In what order, and when? You need another witness to the time.")
            };
            db.evidenceNeededForConclusion = 6;
            db.explanations = new[]
            {
                Opt("intruder", "An intruder forced the study window after eleven and carried him off.", "The window was scored from the inside, and the sill was dry on a night of rain. Nobody came in that way."),
                Opt("staged", "Blackwood staged his own disappearance and left by the window.", "He drugged his own coffee and smashed the watch he trusted? He had arranged to confront a thief, not to run."),
                Opt("clock", "The study clock was moved forward an hour. He was drugged and taken at ten, while the house believed it was eleven.", ""),
                Opt("eleven", "He was taken just after eleven, once the caretaker had gone to bed.", "His watch was smashed at 10:02. Whatever happened had already happened an hour before that.")
            };
            db.correctExplanation = "clock";
            db.culprits = new[]
            {
                Opt("arthur", "Arthur Vale", ""),
                Opt("elena", "Elena Cross", "Elena tore a letter out of fear. She was in the city that night, and she has no key to the archive or the clock."),
                Opt("thomas", "Thomas Reed", "Reed only repeated what the clock told him. He was the person the trick was meant for."),
                Opt("stranger", "An unknown intruder", "Nobody entered from outside. Whoever did this had keys, a tray of coffee, and time alone in the study."),
                Opt("edward", "Edward Blackwood himself", "Blackwood had an appointment with a thief. He was the victim of it.")
            };
            db.correctCulprit = "arthur";
            db.proofSlots = new[]
            {
                new CaseDatabase.ProofSlot { id = "time", question = "What proves the hour was false?", accepted = new[] { "watch", "photo" }, whyNot = "The exhibit you chose for the false hour says nothing certain about the time. You need something that kept better time than the study clock." },
                new CaseDatabase.ProofSlot { id = "hand", question = "What ties this person to the theft?", accepted = new[] { "ink" }, whyNot = "The exhibit you chose does not put anyone's hand on the missing folio. A name blotted out is not a name." },
                new CaseDatabase.ProofSlot { id = "inside", question = "What proves it was done from inside?", accepted = new[] { "latch", "cup" }, whyNot = "The exhibit you chose does not rule out a stranger. Look for something only a person already in the house could have done." }
            };
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            return db;
        }

        static DeductionData Deduction(string id, string title, EvidenceData a, EvidenceData b, string question, string explanation, string notReady)
        {
            var d = Asset<DeductionData>(Folder + "Deductions/Deduction_" + id + ".asset");
            d.id = id;
            d.title = title;
            d.first = a;
            d.second = b;
            d.question = question;
            d.explanation = explanation;
            d.notReadyText = notReady;
            d.requires = new DeductionData[0];
            EditorUtility.SetDirty(d);
            return d;
        }

        public static AudioLibrary BuildAudio()
        {
            var lib = Asset<AudioLibrary>(Folder + "AudioLibrary.asset");
            AudioClip Clip(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/" + n);
            var list = new List<AudioLibrary.Entry>();
            void Add(Sfx id, string file, float v) => list.Add(new AudioLibrary.Entry { id = id, clip = Clip("SFX/" + file + ".wav"), volume = v });
            Add(Sfx.Paper, "paper", 0.8f); Add(Sfx.Inspect, "inspect", 0.7f); Add(Sfx.Collect, "collect", 0.9f);
            Add(Sfx.UiClick, "ui_click", 0.8f); Add(Sfx.UiHover, "ui_hover", 0.45f); Add(Sfx.Success, "success", 0.9f);
            Add(Sfx.Fail, "fail", 0.8f); Add(Sfx.Contradiction, "contradiction", 0.9f); Add(Sfx.DoorOpen, "door_open", 0.8f);
            Add(Sfx.DoorClose, "door_close", 0.8f); Add(Sfx.Drawer, "drawer", 0.8f); Add(Sfx.Chime, "chime", 0.8f); Add(Sfx.Thunder, "thunder", 0.8f);
            lib.effects = list.ToArray();
            lib.footsteps = new[] { Clip("SFX/footstep_1.wav"), Clip("SFX/footstep_2.wav"), Clip("SFX/footstep_3.wav"), Clip("SFX/footstep_4.wav") };
            lib.music = Clip("Music/music_mystery.ogg");
            lib.rain = Clip("SFX/rain_loop.ogg");
            lib.room = Clip("SFX/room_loop.ogg");
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            return lib;
        }
    }
}
