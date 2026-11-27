using Microsoft.VisualBasic;
using Nycthemeron.API.Models;

namespace Nycthemeron.API;

public class GetClasses
{   
    public List<PlayerClass> Classes()
    {
        var TruthApprenticeCards = new GetCards().TruthApprentice();

        var playerClasses = new List<PlayerClass>
        {       
            new PlayerClass //Truth Apprentice
            {
                Name = "TruthApprentice",
                MainClass = "Apprentice",
                SubClass = "Truth",
                Description = "",
                Cards = TruthApprenticeCards
            },
            new PlayerClass //Vanguard
            {
                Name = "Vanguard",
                MainClass = "Warrior",
                SubClass = "Vanguard",
                Description = "",
                Cards = []
            },
            new PlayerClass //Hex Dancer
            {
                Name = "Hex Dancer",
                MainClass = "Rogue",
                SubClass = "Hex Dancer",
                Description = "",
                Cards = []
            },
            new PlayerClass //Arcane Minstrel
            {
                Name = "Arcane Minstrel",
                MainClass = "Spell Weaver",
                SubClass = "Arcane Minstrel",
                Description = "",
                Cards = []
            }
        };
        return playerClasses;


    }
}