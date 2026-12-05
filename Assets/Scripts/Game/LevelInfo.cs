namespace Elddopet
{
    public class LevelInfo
    {
        public int id;
        public string title, place, season, goal, blowHint, motionHint, tapHint;
        public float time = 60f;
        public int star1, star2, star3;
        public bool mosquitoes;
        public bool chef;   // the chef's challenge: warns if the other levels aren't cleared, three stars gives the hat

        public static readonly LevelInfo[] All =
        {
            new LevelInfo
            {
                id = 1, title = "Korvkiosken", place = "Södra hamn", season = "Sommarkväll",
                goal = "Grilla korvarna jämnt runt om.",
                blowHint = "Blås i mikrofonen så glöder kolen.",
                motionHint = "Luta telefonen åt sidan så rullar korvarna. Kolen ligger till vänster.",
                tapHint = "Tryck på en korv för att servera den.",
                time = 60, star1 = 250, star2 = 500, star3 = 750, mosquitoes = true
            },
            new LevelInfo
            {
                id = 2, title = "Burgarkvällen", place = "Trädgården", season = "Sommar",
                goal = "Stek burgarna på båda sidor, med smält ost på.",
                blowHint = "Blås för värme. Mitten är hetast.",
                motionHint = "Knyck telefonen snabbt uppåt så flippas alla burgare.",
                tapHint = "Tryck en gång för ost (efter första flippen), en gång till för att servera.",
                time = 60, star1 = 350, star2 = 700, star3 = 1000, mosquitoes = true
            },
            new LevelInfo
            {
                id = 3, title = "Midsommar", place = "Ängen vid stången", season = "Midsommar",
                goal = "Majskolvarna ska vara grillade hela varvet runt.",
                blowHint = "Blås för värme.",
                motionHint = "Vrid telefonen som en ratt (platt) så rullar kolvarna ett kvarts varv.",
                tapHint = "Tryck på en kolv för att servera.",
                time = 60, star1 = 250, star2 = 480, star3 = 700, mosquitoes = true
            },
            new LevelInfo
            {
                id = 4, title = "Lägerelden", place = "Skogstjärnen", season = "Augustinatt",
                goal = "Gyllenbruna marshmallows. Inte svarta!",
                blowHint = "Blås lätt så växer elden. Börjar en marshmallow brinna: blås HÅRT så slocknar den.",
                motionHint = "Luta telefonen framåt/bakåt för att hålla pinnarna närmare eller längre från elden.",
                tapHint = "Tryck på en marshmallow för att äta den.",
                time = 60, star1 = 700, star2 = 1300, star3 = 1900, mosquitoes = true
            },
            new LevelInfo
            {
                id = 5, title = "Laxen på bryggan", place = "Skärgården", season = "Höst",
                goal = "Plankgrillad lax: jämn, låg värme. Inga flammor!",
                blowHint = "Blås försiktigt. Över röda strecket på värmemätaren blir det flammor.",
                motionHint = "Håll telefonen still! Skakar du spiller du, och flippar du går laxen sönder.",
                tapHint = "Tryck på laxen när den är klar.",
                time = 60, star1 = 120, star2 = 250, star3 = 380, mosquitoes = false
            },
            new LevelInfo
            {
                id = 6, title = "Grillspetten", place = "Stugan i snön", season = "Vinter",
                goal = "Bitarna blir klara olika fort: paprika, halloumi, lök, kött och svamp.",
                blowHint = "Blås för värme. Glöden ligger till höger.",
                motionHint = "Luta för att skjuta spetten in mot glöden. Vrid telefonen (platt) för att snurra dem.",
                tapHint = "Tryck på ett spett för att servera det.",
                time = 70, star1 = 300, star2 = 600, star3 = 900, mosquitoes = false
            },
            new LevelInfo
            {
                id = 7, title = "Chefens prov", place = "Segelbåten i skärgården", season = "Sommarkväll", chef = true,
                goal = "Grillchefens mössa! Burgare på en klotgrill på en gungande båt. Tre stjärnor = mössan.",
                blowHint = "Blås för värme. Kommer en våg slocknar elden en stund, sen får du blåsa liv i den igen.",
                motionHint = "Båten gungar och grillen glider. Luta telefonen emot så den inte åker över relingen! Knyck uppåt för att flippa.",
                tapHint = "Tryck för ost, en gång till för att servera. Kommer måsen: tryck på den innan den tar en burgare!",
                time = 75, star1 = 400, star2 = 800, star3 = 1150, mosquitoes = false
            },
        };

        /// <summary>True when every ordinary level has at least one star.</summary>
        public static bool OthersCleared()
        {
            foreach (var li in All)
                if (!li.chef && UnityEngine.PlayerPrefs.GetInt("stars_" + li.id, 0) < 1) return false;
            return true;
        }
    }
}
