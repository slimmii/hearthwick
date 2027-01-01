// A trade between two players (Scripts/PlayerTrade/Model/TradeOffer.cs): what one side puts in, as text and back, what may
// go in, whether it is all in the bag and whether the other side's fits, and the swap done in both bags.
using System.Linq;
using Hearthwick.Bags;
using Hearthwick.PlayerTrade.Model;

static partial class Program
{
    static void SwapChecks()
    {
        var o = new TradeOffer();
        Check(o.Empty && o.Pack() == "0" && TradeOffer.Unpack(o.Pack()).Empty, "an empty offer");
        o.SetCoins(25);
        Check(o.Set(BagItems.Apple, 3) && o.Set(BagItems.Pearl, 1) && o.Set(BagItems.Apple, 4) && o.Count(BagItems.Apple) == 4 && o.Items.Count == 2, "things go in, and how many changes");
        var back = TradeOffer.Unpack(o.Pack());
        Check(back.SameAs(o) && back.Coins == 25 && back.Items.Select(e => e.Id).SequenceEqual(new[] { BagItems.Apple, BagItems.Pearl }), $"an offer comes through its text whole, in its order ({o.Pack()})");
        Check(o.Set(BagItems.Apple, 0) && o.Count(BagItems.Apple) == 0 && o.Items.Count == 1, "none of it takes it out");
        var six = new TradeOffer();
        var ids = BagItems.All.All.Where(TradeOffer.Tradeable).Select(i => i.Id).Take(7).ToList();
        for (int i = 0; i < 6; i++) six.Set(ids[i], 1);
        Check(!six.Set(ids[6], 1) && six.Items.Count == TradeOffer.Kinds && six.Set(ids[0], 2), "six kinds at most, though more of one already in");
        var junk = TradeOffer.Unpack("x;apple=2;apple=5;Pearl=1;pearl=-3;pumpkin=abc;;=4;cabbage=2;honey");
        Check(junk.Coins == 0 && junk.Count(BagItems.Apple) == 2 && junk.Count(BagItems.Cabbage) == 2 && junk.Items.Count == 2, "a text that does not read is mostly left out");
        Check(TradeOffer.Unpack("-50").Coins == 0 && TradeOffer.Unpack("99999999").Coins == TradeOffer.MaxCoins && TradeOffer.Unpack(null).Empty, "the coins are never negative or beyond the most");
        Check(TradeOffer.Unpack("0;thing_from_the_future=2").Count("thing_from_the_future") == 2, "a thing this version does not know still comes through");
        Check(!TradeOffer.Tradeable(BagItems.All.Get(BagItems.SeaCrystal)) && BagItems.All.All.Where(i => !i.Bound).All(TradeOffer.Tradeable) && BagItems.All.All.Count(i => i.Bound) == 3,
            "everything can be traded but the Crystal of the Sea, the pickaxe and the longbow");

        // what goes out is in the bag
        var a = new Bag(); a.Put(BagItems.Apple, 10); a.Put(BagItems.SeaCrystal); a.Earn(30);
        var give = new TradeOffer(); give.Set(BagItems.Apple, 10); give.SetCoins(30);
        Check(give.Lacks(a) == null, "it is all in the bag");
        give.SetCoins(31);
        Check(give.Lacks(a) == "coins", "not more coins than are in the purse");
        give.SetCoins(30); give.Set(BagItems.SeaCrystal, 1);
        Check(give.Lacks(a) == BagItems.SeaCrystal, "the crystal does not go");
        a.Take(BagItems.Apple, 4);
        Check(give.Trim(a) && give.Count(BagItems.Apple) == 6 && give.Count(BagItems.SeaCrystal) == 0 && give.Lacks(a) == null && !give.Trim(a), "what left the bag meanwhile leaves the offer");

        // what comes in fits, once ours has gone
        var b = new Bag(); b.Put(BagItems.Apple, 12); b.Put(BagItems.Pearl, 1);
        var bGives = new TradeOffer(); bGives.Set(BagItems.Pearl, 1);
        Check(TradeOffer.NoRoom(b, bGives, give) == BagItems.Apple, "no room for six more apples in a bag full of them");
        bGives.Set(BagItems.Apple, 6);
        Check(TradeOffer.NoRoom(b, bGives, give) == null, "there is, once six of them go the other way");
        Check(TradeOffer.NoRoom(b, new TradeOffer(), TradeOffer.Unpack("0;thing_from_the_future=1")) == "thing_from_the_future", "a thing this game does not know fits nowhere");

        // the swap, each side in its own bag
        int applesBefore = a.Count(BagItems.Apple) + b.Count(BagItems.Apple), pearlsBefore = a.Count(BagItems.Pearl) + b.Count(BagItems.Pearl), coinsBefore = a.Coins + b.Coins;
        TradeOffer.Swap(a, give, bGives, 4, "Hearthwick");
        TradeOffer.Swap(b, bGives, give, 4, "Hearthwick");
        Check(a.Count(BagItems.Apple) == 6 && a.Count(BagItems.Pearl) == 1 && a.Coins == 0 && a.Has(BagItems.SeaCrystal), "the one side gave what it put in and got the other's");
        Check(b.Count(BagItems.Apple) == 12 && b.Count(BagItems.Pearl) == 0 && b.Coins == 30, "and the other side the other way round");
        Check(a.Count(BagItems.Apple) + b.Count(BagItems.Apple) == applesBefore && a.Count(BagItems.Pearl) + b.Count(BagItems.Pearl) == pearlsBefore && a.Coins + b.Coins == coinsBefore,
            "nothing is made or lost in a swap");
        Check(give.Worth() == 30 + 6 * BagItems.All.Get(BagItems.Apple).Price, "what an offer is worth: the plain prices and the coins");
    }
}
