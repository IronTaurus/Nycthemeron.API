namespace Nycthemeron.API;
using Nycthemeron.API.Models;
public class GetCards
{   
    public List<Card> TruthApprentice()
    {
        return new List<Card>
        {       
            new Card //True Aim/Javelin of Verity
            {
                MainClass = "Apprentice",
                SubClass = "Truth",
                Tier = "1",
                Charges = 0,
                SunTitle = "True Aim",
                SunActionTypes = new List<string> { "Response" },
                SunAbilityType = "Spell",
                SunSpiritCost = 2,
                SunRuleText = @"At any moment choose one that lasts until the end of this turn: 
                - The next ranged attack of a target creature gains an additional <b>5</b> in range and can move around obstacles, this attack ignores vision impairing inflictions and Critical Failure.
                - The next melee attack of a target creature gains an additional 1 in range and +1 in damage, this attack ignores vision impairing inflictions and Critical Failure.
                ",
                SunRequirements = "Divine connection, Verbal, Somatic",
                SunImage = "01_sun_trueaim.png",
                MoonTitle = "Javelin of Verity",
                MoonActionTypes = new List<string> { "Attack" },
                MoonAbilityType = "Spell",
                MoonSpiritCost = 2,
                MoonRuleText = @"Deal <b>2</b>{ac} <b>+2</b> radiant damage to target creature.<br>
                If the target is inflicted by <i>The All Seeing Eye</i> they do a check against a body infliction, if they fail they are inflicted by your choice of either silence or cripple.",
                MoonRequirements = "Divine connection, Verbal, Somatic",
                MoonImage = "01_moon_javelinofverity.png"
            }
        };
    }
};