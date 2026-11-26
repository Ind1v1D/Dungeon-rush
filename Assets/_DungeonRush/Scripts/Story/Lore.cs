using System.Collections.Generic;
using UnityEngine;

namespace DungeonRush.Story
{
    public struct Line
    {
        public Lore.Speaker Speaker;
        public string Text;

        public Line(Lore.Speaker speaker, string text)
        {
            Speaker = speaker;
            Text = text;
        }
    }

    public struct NoteEntry
    {
        public string Id;
        public string Title;
        public string Body;
    }

    /// <summary>
    /// Every word of the story in one place: shard dialogue, echo scenes, notes, frozen people and
    /// the two endings. Writers can edit this file without touching any gameplay code.
    /// Level objects refer to entries by id (e.g. "a1_wake").
    /// </summary>
    public static class Lore
    {
        public enum Speaker { Narrator, Kael, Memory, Will, Hope, Cinder, Orrin, Elira, Smith, Servant }

        public static string Name(Speaker s)
        {
            switch (s)
            {
                case Speaker.Memory: return "Shard of Memory";
                case Speaker.Will: return "Shard of Will";
                case Speaker.Hope: return "Shard of Hope";
                case Speaker.Orrin: return "Orrin, the Hollow King";
                case Speaker.Elira: return "Queen Elira";
                case Speaker.Smith: return "Royal Smith";
                case Speaker.Servant: return "Thawed Servant";
                case Speaker.Narrator: return "";
                default: return s.ToString();
            }
        }

        public static Color Colour(Speaker s)
        {
            switch (s)
            {
                case Speaker.Memory: return new Color(0.7f, 0.85f, 1f);
                case Speaker.Will: return new Color(1f, 0.55f, 0.25f);
                case Speaker.Hope: case Speaker.Cinder: return new Color(1f, 0.85f, 0.5f);
                case Speaker.Orrin: return new Color(0.75f, 0.55f, 1f);
                case Speaker.Elira: return new Color(0.9f, 0.9f, 1f);
                case Speaker.Narrator: return new Color(0.85f, 0.85f, 0.85f);
                default: return new Color(0.95f, 0.9f, 0.8f);
            }
        }

        private static Line M(string t) => new Line(Speaker.Memory, t);
        private static Line W(string t) => new Line(Speaker.Will, t);
        private static Line H(string t) => new Line(Speaker.Hope, t);
        private static Line C(string t) => new Line(Speaker.Cinder, t);
        private static Line O(string t) => new Line(Speaker.Orrin, t);
        private static Line N(string t) => new Line(Speaker.Narrator, t);

        public static readonly Line[] HopeGivesParry =
        {
            H("His storm is only grief, Kael. Don't run from it — give it back to him."),
            H("Strike the orbs the moment they reach you. [R]"),
        };

        private static readonly Dictionary<string, Line[]> Dialogues = new Dictionary<string, Line[]>
        {
            // ------------------------------------------------------------ Act I — The Crownhall
            ["a1_wake"] = new[]
            {
                N("Beneath the frozen castle of Aldren, the last Emberguard wakes."),
                M("Kael...? You're warm. You're still warm. Oh, thank the flame."),
                M("I am... a piece of someone. A memory. I can't remember whose."),
                M("Follow my light. And stay close to the fire — the cold here is hungry."),
            },
            ["a1_corridor"] = new[]
            {
                M("The castle guards. They gathered here when the cold came, and it caught them standing."),
                M("I know their names. I don't know why I know their names."),
                M("That brazier is dead, but your spark isn't. Light it. [E]"),
            },
            ["a1_kitchen"] = new[]
            {
                M("Something moves in the kitchen. Shapes, made of frost and dark."),
                M("They were not people. They are the cold itself. Don't hold back."),
            },
            ["a1_gallery"] = new[]
            {
                M("Careful — a crawler. It stops, it glows, then it charges straight ahead."),
                M("Roll aside and strike its back while it recovers."),
            },
            ["a1_armory"] = new[]
            {
                M("The guard armory. Look — a bow, still on its rack."),
                M("Not every enemy can be reached with a blade."),
            },
            ["a1_bow"] = new[]
            {
                M("See the switch across the chasm? An arrow could reach it."),
            },
            ["a1_chapel"] = new[]
            {
                M("The chapel... she used to hide here from her lessons. Behind a loose stone."),
                M("Rubble blocks the way on. A heavier blow might clear it."),
            },
            ["a1_campfire"] = new[]
            {
                M("A campfire. Rest here, Kael. The fire will remember you."),
                M("If you fall, you'll wake beside it. And the embers you gather can make you stronger."),
            },
            ["a1_throne_echo"] = new[]
            {
                N("An echo of the past flickers in the frost..."),
                C("Father, stop! The Core isn't yours to spend!"),
                O("Your mother is dying, Cinder. I will burn every hearth in Aldren to keep her."),
                C("Then you'll lose us both."),
                M("That voice... That was her. That was... me?"),
            },
            ["a1_throne_clear"] = new[]
            {
                new Line(Speaker.Servant, "...is it morning? It's so cold. The princess — she ran to the Core. Please... find her."),
                M("He's slipping back into the ice. But he spoke. They're still in there."),
                M("Behind the throne. There are stairs, going down."),
            },
            ["a1_end"] = new[]
            {
                M("Kael, I can't follow you down there. The cold is too deep for something as small as me."),
                M("I remember now. Her name was Cinder. My name is Cinder."),
                M("Take my light. All of it. Remember them for me."),
                N("The Shard of Memory sinks into Kael's chest. His spark burns brighter."),
            },

            // ------------------------------------------------------------ Act II — The Molten Forge
            ["a2_arrive"] = new[]
            {
                W("Finally. Another warm body. Don't just stand there gawking at the lava."),
                W("I'm the part of her that ran to the Core and didn't stop. Call me Will."),
                W("Memory's inside you now? Good. She was always too soft for this place."),
            },
            ["a2_staff"] = new[]
            {
                W("The court mage's staff. Fire answers fire."),
                W("Those braziers are behind bars. Throw a fireball through them."),
            },
            ["a2_bellows"] = new[]
            {
                W("The bellows. One good pump cools the lava for a few breaths."),
                W("Then it's soup again. Don't dawdle."),
            },
            ["a2_hammers"] = new[]
            {
                W("The Hammer Line. Time your steps between the swings."),
                W("Or better — lead the brutes underneath. The hammers don't care who they flatten."),
            },
            ["a2_smelter_echo"] = new[]
            {
                N("An echo of the past flickers in the heat..."),
                new Line(Speaker.Smith, "The King's own armour, Majesty? Melted down?"),
                O("All of it. Build a cage around the Core. Its fire goes where I say."),
                new Line(Speaker.Smith, "And the princess? She begged us to stop."),
                O("My daughter is a child."),
                W("I was not a child. I was right."),
            },
            ["a2_forgemaster"] = new[]
            {
                W("The Forgemaster. He built the cage. He's tended the fire ever since, and it ate everything he was."),
                W("He's armoured in heat. When he glows white, he's overheated — that's when you hit him."),
                W("Or shoot the bellows on the walls. Cold air quenches him."),
            },
            ["a2_end"] = new[]
            {
                W("He was a good smith once. He made me a little silver bird when I was six."),
                W("Take my fire, Kael. When you need to cross what can't be crossed — burn a path. [Shift]"),
                W("Father is down there. And so is the rest of me."),
                N("The Shard of Will flares and sinks into Kael's chest."),
            },

            // ------------------------------------------------------------ Act III — The Hollow Throne
            ["a3_corridor"] = new[]
            {
                H("Kael. It's me. Almost all of me — Memory and Will are in your spark; I can feel them."),
                C("For the first time since the fire, I can speak with one voice."),
                C("These statues... Mother, Father and me. He carved them after. He still loves us."),
                C("That's the worst part."),
            },
            ["a3_campfire"] = new[]
            {
                C("Rest. Whatever is behind that door... thank you for carrying me this far."),
            },
            ["a3_king"] = new[]
            {
                O("Another thief, come for my fire."),
                C("Father! It's me!"),
                O("My daughter is dead. I heard her die in the flame."),
                O("Kneel, Emberguard, and give me that spark."),
            },
            ["a3_ending"] = new[]
            {
                N("The crown splits. The storm falls silent."),
                O("...Cinder? That voice. My girl... you're inside the boy's light."),
                C("It's me, Papa. You have to let her go. Mother is gone."),
                O("I only wanted to keep her warm."),
                C("I know. Let us keep everyone warm instead."),
                N("The Core waits, cracked and dim. Only Kael's spark and Cinder's soul can relight it."),
            },
            ["ending_give"] = new[]
            {
                C("Together, then?"),
                new Line(Speaker.Kael, "Together."),
                N("Kael stepped into the Core, and the light that came out of it was gold and white and warm."),
                N("Dawn returned to Aldren for the first time in a hundred winters. In the Crownhall, the frozen woke and wept and laughed."),
                C("Goodbye, Kael. Thank you for remembering me."),
                N("No one ever found the last Emberguard. But on cold nights the Core burns a little warmer, and sometimes it sounds like two voices laughing."),
            },
            ["ending_alone"] = new[]
            {
                C("No, Kael. This was always mine to finish."),
                C("Keep your spark. Someone has to tell them what happened down here."),
                N("Cinder drew her light out of Kael's chest and stepped into the Core, and it remembered how to burn."),
                N("The kingdom woke. The cook ladled soup. The guards rubbed their hands and asked what day it was."),
                N("Kael lived a long life. Every year, on the longest night, he lights a single brazier in the Crownhall and says her name."),
            },
        };

        public static Line[] Get(string id)
        {
            if (!string.IsNullOrEmpty(id) && Dialogues.TryGetValue(id, out Line[] lines)) return lines;
            Debug.LogWarning("Dungeon Rush: missing dialogue '" + id + "'");
            return new Line[0];
        }

        // ---------------------------------------------------------------- frozen people

        private static readonly Dictionary<string, string> Frozen = new Dictionary<string, string>
        {
            ["guard_tomas"] = "Tomas, the gate guard. He let the children ride his shoulders on festival days.",
            ["guard_ilse"] = "Ilse. She was writing to her sister when the cold came. The quill is still in her hand.",
            ["guard_young"] = "The youngest guard. First week on duty. He saluted me every morning.",
            ["cook"] = "The cook. She brought soup to the guards every night.",
            ["scullion"] = "A scullery boy, reaching for the last warm coal.",
            ["minstrel"] = "The court minstrel. He was halfway through a song about spring.",
            ["noble_pair"] = "Lord and Lady Varn. They argued about everything — except each other.",
            ["nurse"] = "The queen's nurse. She never left her side. Not even at the end.",
            ["child"] = "A child, holding up her hands to a hearth that went out.",
            ["chancellor"] = "The chancellor. He told Father it couldn't be done. Father didn't listen.",
            ["smith_frozen"] = "A forge apprentice, caught mid-swing. The heat here never reached him in time.",
        };

        public static string FrozenLine(string id)
        {
            return Frozen.TryGetValue(id, out string s) ? s : "Someone who was waiting for the fire to come back.";
        }

        // ---------------------------------------------------------------- notes (codex)

        public static readonly NoteEntry[] Notes =
        {
            new NoteEntry { Id = "n_guard_log", Title = "Gate Guard's Log",
                Body = "Third night of the frost. The braziers will not stay lit. The King has gone below to the Core again and has not come up.\n\nThe princess came through at midnight, running. I asked where she was going. She said, \"To stop him.\" I should have gone with her." },
            new NoteEntry { Id = "n_cook", Title = "Kitchen Slate",
                Body = "Soup for the gate — 6 bowls.\nSoup for the chapel — 2 bowls (the little one hides there again, add honey).\nNO soup for the King's table, he does not eat any more.\nAsk the chancellor about firewood. Again." },
            new NoteEntry { Id = "n_cinder_letter", Title = "Cinder's Letter to her Father",
                Body = "Papa,\n\nI know what you mean to do with the Core. The smiths told me about the cage.\n\nMother would not want this. She would not want one warm room if it cost every other hearth in Aldren. You know she wouldn't.\n\nIf you go down there tonight, I am coming after you.\n\n— C." },
            new NoteEntry { Id = "n_queen_diary1", Title = "Queen Elira's Diary (I)",
                Body = "The physicians whisper when they think I sleep. I am not afraid, truly. I only worry for Orrin. He loves like a forge burns — all at once, and too hot.\n\nCinder read to me today. She does the voices badly on purpose to make me laugh." },
            new NoteEntry { Id = "n_queen_diary2", Title = "Queen Elira's Diary (II)",
                Body = "Orrin says there is a way. That the Core could carry its fire into me and burn the sickness out.\n\nI told him no. I told him the kingdom needs that fire more than I need more winters.\n\nHe kissed my forehead and said nothing. That is how I know he has already decided." },
            new NoteEntry { Id = "n_smith_order", Title = "Royal Smithy: Work Order",
                Body = "BY ORDER OF THE KING:\n• Melt the royal armoury, every piece, crown regalia included.\n• Forge a cage of nine ribs around the Ember Core.\n• Fit a channel to carry its flame to the Queen's chambers.\n\nNote in the margin, in a different hand: The princess has asked us to stop. What are we to do?" },
            new NoteEntry { Id = "n_forgemaster", Title = "The Forgemaster's Journal",
                Body = "The cage holds. The fire screams in it. I have not slept since it was lit.\n\nThe heat is in my arms now. In my chest. I think I am becoming part of the forge.\n\nIf the little princess reads this — I am sorry about the bird. I never finished the second wing." },
            new NoteEntry { Id = "n_orrin", Title = "Orrin's Unsent Letter",
                Body = "Elira,\n\nThe fire did not save you. It took you, and it took our girl, and it took my kingdom, and I still cannot stop feeding it.\n\nI carved the three of us in stone so I would not forget your faces. I forget them anyway.\n\nIf anyone finds this: let the Core go out. I am not strong enough to." },
        };

        public static NoteEntry? FindNote(string id)
        {
            foreach (NoteEntry n in Notes) if (n.Id == id) return n;
            return null;
        }
    }
}
