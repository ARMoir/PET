namespace PET;

public static class Sprites
{
    // All sprite characters are printable 7-bit ASCII; no graphics assets.
    private static readonly Dictionary<Species, string[]> Adults = new()
    {
        [Species.Cat] = new[] { @" /\_/\ ", @"( o.o )", @" > ^ < ", @" /   \ ", @"(_)_(_)~" },
        [Species.Dog] = new[] { @" __   __ ", @"/  \_/  \", @"|  o o  |", @" \  Y  / ", @" /     \ ", @"(_/   \_)" },
        [Species.Rabbit] = new[] { @" (\ /) ", @"  | |  ", @" (o.o) ", @" / > \ ", @"(_/ \_)" },
        [Species.Duck] = new[] { @"   __  ", @" >(o ) ", @"  (  \ ", @" (    )", @"  '--' ", @"  _/\_ " },
        [Species.Turtle] = new[] { @"     __ ", @" ___/o )", @"/  ___\ ", @"| /_|_\|", @"(_/___\)" },
        [Species.Frog] = new[] { @"  _   _  ", @" (o)_(o) ", @"/       \", @"\  ___  /", @" /     \ ", @"(_/   \_)" },
        [Species.Hamster] = new[] { @" ()   () ", @" /-----\ ", @"| o . o |", @"|  (.)  |", @" \     / ", @"  '---'  " },
        [Species.Owl] = new[] { @" ,___, ", @" (O,O) ", @" /)v)  ", @"(    ) ", @" '-m-m'" },
        [Species.Fox] = new[] { @" /\   /\ ", @"(  o o  )", @" \  v  / ", @" /     \ ", @"(____)  }", @"     \_/ " },
        [Species.Dragon] = new[] { @" /\  /\  ", @"( o..o ) ", @" \ vv /  ", @" /|  |\_/", @"/ |  |   ", @"  U--U   " },
        [Species.Alien] = new[] { @"  .----.  ", @" /      \ ", @"| O    O |", @" \  ..  / ", @"  '----'  ", @"   /||\   " }
    };

    // Inspired by the original BabyPoop1/BabyPoop2 frames.
    public static string[] Poop(bool large, int frame)
    {
        // Keep the original @ pile and animated ! stink marks, even at Poop == 1.
        if (!large)
            return new[]
            {
                frame % 2 == 0 ? "   ! ~   " : "   ~ !   ",
                "    @    ",
                "   @@@   ",
                "  @@@@@  "
            };
        return new[]
        {
            frame % 2 == 0 ? "  ! ~ !  " : "  ~ ! ~  ",
            "   @@@   ",
            "  @@@@@  ",
            " @@@@@@@ "
        };
    }

    public static string[] Frame(PetState s, bool asleep, int frame, string activity)
    {
        if (s.Stage == LifeStage.Dead)
            return new[] { "   +   ", "   |   ", " --+-- ", "   |   ", "  RIP  " };
        if (s.Stage == LifeStage.Egg)
            return (frame % 8 / 2) switch
            {
                0 => new[] { "  ___  ", " /   \\ ", "/     \\", "|     |", "\\     /", " '---' " },
                1 => new[] { " ___   ", "/   \\  ", "|    \\ ", "|     |", "\\     /", " '---' " },
                2 => new[] { "   ___ ", "  /   \\", " /     \\", " |     |", " \\     /", "  '---'" },
                _ => new[] { "  ___  ", " /   \\ ", "/     \\", "|_/\\__|", "\\     /", " '---' " }
            };
        string[] body = s.Stage switch
        {
            LifeStage.Baby => new[] { "  .-.  ", " (o.o) ", " ( ^ ) ", "  '-'  " },
            LifeStage.Teen => s.Temperament switch
            {
                Temperament.Playful => new[] { @" /\_/\ ", "( o.o )", " > ^ < ", @" /   \ ", "(_)_(_)" },
                Temperament.Curious => new[] { @" /\ /\ ", "( O.O )", " ( v ) ", @" /| |\ " },
                _ => new[] { "  .---. ", " ( o.o )", " (     )", "  '---' " }
            },
            _ => Adults.TryGetValue(s.Species, out var art) ? art : new[] { " (o.o) " }
        };
        char? eye = asleep ? '-' : s.Sick > 100 ? 'x' :
            activity == "play" ? '^' : frame % 13 == 0 ? '-' : null;
        var result = body.Select(line => eye is char c ? line.Replace('o', c).Replace('O', c) : line).ToList();
        if (asleep) result.Insert(0, frame % 2 == 0 ? "      z" : "     zZ");
        else if (activity == "feed") result.Add(frame % 2 == 0 ? "  (munch)" : "  (nom!)");
        else if (activity == "play") result.Add(frame % 2 == 0 ? "    o" : " o");
        else if (s.Sick > 100) result.Add("  *cough*");
        return result.ToArray();
    }
}
