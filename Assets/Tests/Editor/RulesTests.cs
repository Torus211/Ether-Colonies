using System;
using System.Linq;
using NUnit.Framework;

namespace SkyIslands.Tests
{
    public class RulesTests
    {
        GameModel g;
        [SetUp] public void Setup(){g=GameModel.New(41,new[]{false,true,true});}
        void Stock(int player,params int[] amounts){for(int r=0;r<5;r++){g.bank[r]+=g.players[player].stock[r]-amounts[r];g.players[player].stock[r]=amounts[r];}}
        void FinishSetup(){int limit=0;while(g.IsSetup&&limit++<20)g.BotStep();Assert.AreEqual(Phase.Roll,g.phase);}
        [TestCase(3)] [TestCase(4)] public void BoardAndDeckHaveOfficialInventory(int players)
        {
            g=GameModel.New(141,Enumerable.Repeat(true,players).ToArray());Assert.AreEqual(19,g.hexes.Count);Assert.AreEqual(54,g.vertices.Count);Assert.AreEqual(72,g.roads.Count);
            CollectionAssert.AreEqual(new[]{4,3,4,4,3,1},Enumerable.Range(0,6).Select(r=>g.hexes.Count(h=>h.resource==r)).ToArray());
            CollectionAssert.AreEqual(new[]{14,2,2,2,5},Enumerable.Range(0,5).Select(c=>g.deck.Count(x=>x==c)).ToArray());Assert.AreEqual(18,g.vertices.Count(v=>v.port!=-2));Assert.IsNull(g.Validate());
        }
        [Test] public void TwoPlayerVariantIsNotAvailable(){Assert.Throws<ArgumentException>(()=>GameModel.New(1,new[]{false,true}));}
        [TestCase(3)] [TestCase(4)] public void SetupIsSnakeOrderAndSecondHomesReceiveResources(int count)
        {
            g=GameModel.New(63,Enumerable.Repeat(true,count).ToArray());var order=g.setupOrder;CollectionAssert.AreEqual(order.Take(count).Reverse(),order.Skip(count));
            for(int n=0;n<count*2;n++)
            {
                int p=g.current;Assert.AreEqual(order[n],p);var chosen=g.vertices.First(v=>g.CanSettle(v.id));int[] before=(int[])g.players[p].stock.Clone();var adjacent=g.AdjacentTiles(chosen.id).Where(h=>h.resource<5).ToArray();
                Assert.IsTrue(g.Settle(chosen.id));for(int r=0;r<5;r++)Assert.AreEqual(before[r]+(n>=count?adjacent.Count(h=>h.resource==r):0),g.players[p].stock[r]);
                Assert.IsTrue(g.BuildRoad(g.roads.First(e=>g.CanRoad(e.id)).id));
            }
            Assert.AreEqual(g.first,g.current);Assert.AreEqual(Phase.Roll,g.phase);foreach(int p in Enumerable.Range(0,count)){Assert.AreEqual(2,g.vertices.Count(v=>v.owner==p));Assert.AreEqual(2,g.roads.Count(e=>e.owner==p));}Assert.IsNull(g.Validate());
        }
        [Test] public void DistanceRuleAppliesToEveryPlayersBuildings()
        {
            int v=g.vertices.First().id;g.Settle(v);g.BuildRoad(g.roads.First(e=>g.CanRoad(e.id)).id);foreach(var e in g.Edges(v))Assert.IsFalse(g.CanSettle(g.Other(e,v)));
        }
        [Test] public void SettlementNeedsAnOwnRoadAndRejectedBuildIsAtomic()
        {
            g.phase=Phase.Main;Stock(g.current,5,5,5,4,0);var before=(int[])g.players[g.current].stock.Clone();Assert.IsFalse(g.Settle(0));CollectionAssert.AreEqual(before,g.players[g.current].stock);Assert.AreEqual(-1,g.vertices[0].owner);
        }
        [Test] public void ForeignBuildingsBlockRoadExtensionForAllOpponents()
        {
            g.phase=Phase.Main;int player=g.current;var v=g.vertices.First(n=>g.Edges(n.id).Count()==3);var edges=g.Edges(v.id).ToArray();edges[0].owner=player;
            foreach(int opponent in Enumerable.Range(0,3).Where(p=>p!=player)){v.owner=opponent;v.level=1;Assert.IsFalse(g.CanRoad(edges[1].id));}v.owner=-1;v.level=0;Assert.IsTrue(g.CanRoad(edges[1].id));
        }
        [Test] public void DicePayEveryPlayerAndCitiesPayTwice()
        {
            var h=g.hexes.First(t=>t.number==6);g.robber=g.hexes.First(t=>t.resource==5).id;g.vertices[h.corners[0]].owner=0;g.vertices[h.corners[0]].level=1;g.vertices[h.corners[2]].owner=1;g.vertices[h.corners[2]].level=2;g.phase=Phase.Roll;
            Assert.IsTrue(g.ResolveRoll(3,3));Assert.AreEqual(1,g.players[0].stock[h.resource]);Assert.AreEqual(2,g.players[1].stock[h.resource]);Assert.AreEqual(16,g.bank[h.resource]);Assert.IsFalse(g.RollDice());
        }
        [Test] public void RobberPreventsProduction()
        {
            var h=g.hexes.First(t=>t.number==6);g.robber=h.id;g.vertices[h.corners[0]].owner=0;g.vertices[h.corners[0]].level=2;g.phase=Phase.Roll;g.ResolveRoll(3,3);Assert.AreEqual(0,g.Hand(0));
        }
        [Test] public void SupplyShortageAffectsAllRecipientsOrGivesSinglePlayerRemainder()
        {
            var h=g.hexes.First(t=>t.number==6);int r=h.resource;g.vertices[h.corners[0]].owner=0;g.vertices[h.corners[0]].level=2;g.vertices[h.corners[2]].owner=1;g.vertices[h.corners[2]].level=1;
            g.players[2].stock[r]=18;g.bank[r]=1;g.phase=Phase.Roll;g.ResolveRoll(3,3);Assert.AreEqual(0,g.players[0].stock[r]);Assert.AreEqual(0,g.players[1].stock[r]);
            g.vertices[h.corners[2]].owner=-1;g.vertices[h.corners[2]].level=0;g.phase=Phase.Roll;g.ResolveRoll(3,3);Assert.AreEqual(1,g.players[0].stock[r]);Assert.AreEqual(0,g.bank[r]);
        }
        [Test] public void SevenRequiresExactChosenDiscardAndNewRobberTile()
        {
            Stock(0,4,2,2,1,0);Stock(1,0,0,0,0,7);g.phase=Phase.Roll;g.ResolveRoll(3,4);Assert.AreEqual(4,g.discardDue[0]);Assert.AreEqual(0,g.discardDue[1]);Assert.IsFalse(g.Discard(new[]{1,0,0,0,0}));
            Assert.IsTrue(g.Discard(new[]{3,1,0,0,0}));Assert.AreEqual(5,g.Hand(0));Assert.AreEqual(Phase.Robber,g.phase);Assert.IsFalse(g.MoveRobber(g.robber));Assert.IsNull(g.Validate());
        }
        [Test] public void TheftOnlyAllowsAdjacentOpponentWithCards()
        {
            int current=g.current,other=(current+1)%3;var h=g.hexes.First(t=>t.id!=g.robber);g.vertices[h.corners[0]].owner=other;g.vertices[h.corners[0]].level=1;g.players[other].stock[4]=1;g.bank[4]--;g.phase=Phase.Robber;
            g.MoveRobber(h.id);Assert.AreEqual(Phase.Steal,g.phase);Assert.IsFalse(g.Steal(current));Assert.IsTrue(g.Steal(other));Assert.AreEqual(1,g.players[current].stock[4]);Assert.AreEqual(0,g.Hand(other));Assert.IsNull(g.Validate());
        }
        [Test] public void PortsRequireBuildingsAndChangeOnlyTheirResourceRate()
        {
            g.phase=Phase.Main;int p=g.current;var generic=g.vertices.First(v=>v.port==-1);Assert.AreEqual(4,g.TradeRate(0));generic.owner=p;generic.level=1;Assert.AreEqual(3,g.TradeRate(0));var specific=g.vertices.First(v=>v.port==4);specific.owner=p;specific.level=1;Assert.AreEqual(2,g.TradeRate(4));Assert.AreEqual(3,g.TradeRate(0));
            Stock(p,4,0,0,0,2);Assert.IsTrue(g.BankTrade(4,3));Assert.AreEqual(1,g.players[p].stock[3]);Assert.IsFalse(g.BankTrade(3,3));Assert.IsNull(g.Validate());
        }
        [Test] public void DomesticTradeRequiresBothHandsAndNeverAllowsGifts()
        {
            g.phase=Phase.Main;int a=g.current,b=(a+1)%3;Stock(a,2,0,0,0,0);Stock(b,0,1,0,0,0);var give=new[]{2,0,0,0,0};var take=new[]{0,1,0,0,0};
            Assert.IsFalse(g.Trade(b,give,new int[5]));Assert.IsTrue(g.Trade(b,give,take));Assert.AreEqual(1,g.players[a].stock[1]);Assert.AreEqual(2,g.players[b].stock[0]);Assert.IsNull(g.Validate());
        }
        [Test] public void NewDevelopmentCardsWaitAndOnlyOneCanBePlayed()
        {
            int p=g.current;g.phase=Phase.Main;Stock(p,0,0,1,1,1);g.deck.Clear();g.deck.Add(0);Assert.IsTrue(g.BuyCard());Assert.IsFalse(g.Play(Development.Knight));
            g.players[p].fresh[0]=0;Assert.IsTrue(g.Play(Development.Knight));Assert.AreEqual(Phase.Robber,g.phase);g.MoveRobber(g.hexes.First(h=>h.id!=g.robber).id);g.players[p].cards[3]=1;Assert.IsFalse(g.Play(Development.Monopoly));
        }
        [Test] public void KnightBeforeDiceReturnsToRollAndDoesNotDiscard()
        {
            g.phase=Phase.Roll;g.players[g.current].cards[0]=1;Stock(g.current,8,0,0,0,0);g.Play(Development.Knight);Assert.AreEqual(Phase.Robber,g.phase);Assert.AreEqual(8,g.Hand(g.current));g.MoveRobber(g.hexes.First(h=>h.id!=g.robber).id);Assert.AreEqual(Phase.Roll,g.phase);
        }
        [Test] public void InventionAndMonopolyChooseResourcesAndConserveCards()
        {
            g.phase=Phase.Main;int p=g.current,other=(p+1)%3;g.players[p].cards[2]=1;g.Play(Development.Plenty);g.ChooseResource(4);g.ChooseResource(4);Assert.AreEqual(2,g.players[p].stock[4]);Assert.AreEqual(Phase.Main,g.phase);
            g.players[p].playedCard=false;g.players[p].cards[3]=1;g.players[other].stock[4]=3;g.bank[4]-=3;g.Play(Development.Monopoly);g.ChooseResource(4);Assert.AreEqual(5,g.players[p].stock[4]);Assert.AreEqual(0,g.players[other].stock[4]);Assert.IsNull(g.Validate());
        }
        [Test] public void LongestRoadCountsLoopsButNotBranchesTwice()
        {
            int p=g.current;var h=g.hexes.First(t=>t.q==0&&t.r==0);foreach(var e in g.roads.Where(e=>h.corners.Contains(e.a)&&h.corners.Contains(e.b)))e.owner=p;
            Assert.AreEqual(6,g.LongestRoad(p));var tail=g.Edges(h.corners[0]).First(e=>e.owner<0);tail.owner=p;Assert.AreEqual(7,g.LongestRoad(p));g.vertices[h.corners[0]].owner=(p+1)%3;g.vertices[h.corners[0]].level=1;Assert.AreEqual(6,g.LongestRoad(p));
        }
        [Test] public void LargestArmyRetainsOwnerOnTieAndTransfersOnlyWhenExceeded()
        {
            g.players[0].knights=3;g.RecalculateAwards();Assert.AreEqual(0,g.armyOwner);g.players[1].knights=3;g.RecalculateAwards();Assert.AreEqual(0,g.armyOwner);g.players[1].knights=4;g.RecalculateAwards();Assert.AreEqual(1,g.armyOwner);
        }
        [Test] public void HiddenVictoryPointsWinImmediatelyButOnlyOnOwnersTurn()
        {
            int p=g.current;g.phase=Phase.Main;foreach(var v in g.vertices.Take(4)){v.owner=p;v.level=2;}g.players[p].cards[4]=1;Stock(p,0,0,1,1,1);g.deck.Clear();g.deck.Add(4);g.BuyCard();Assert.AreEqual(p,g.winner);Assert.AreEqual(Phase.Finished,g.phase);Assert.AreEqual(8,g.VisibleScore(p));Assert.AreEqual(10,g.Score(p));
        }
        [Test] public void InvalidSaveCannotIntroduceNegativeResources(){g.players[0].stock[0]=-1;Assert.IsNotNull(g.Validate());}
        [TestCase(3,11)] [TestCase(3,41)] [TestCase(4,11)] [TestCase(4,41)]
        public void FullBotGamePreservesSupplyAndEndsWithTenPoints(int count,int seed)
        {
            g=GameModel.New(seed,Enumerable.Repeat(true,count).ToArray());int steps=0;while(g.winner<0&&steps++<14000){g.BotStep();Assert.IsNull(g.Validate(),"seed "+seed+" step "+steps);}
            Assert.GreaterOrEqual(g.winner,0,"AI stalled in "+g.phase+" turn "+g.turn);Assert.GreaterOrEqual(g.Score(g.winner),10);Assert.AreEqual(g.current,g.winner);
        }
        [Test] public void SameSeedCreatesTheSameMapAndRandomSequence()
        {
            var a=GameModel.New(122,new[]{true,true,true});var b=GameModel.New(122,new[]{true,true,true});CollectionAssert.AreEqual(a.hexes.Select(h=>h.resource),b.hexes.Select(h=>h.resource));for(int n=0;n<36;n++)Assert.AreEqual(a.NextRandom(6),b.NextRandom(6));
        }
    }
}
