using System;
using System.Linq;
using System.Collections.Generic;

namespace SkyIslands
{
    /// <summary>Deterministic utility AI. Uses public board state and its own hand;
    /// opponents' private development cards and resource composition are not inspected.</summary>
    public static class BotPolicy
    {
        public static int Pips(int number)=>number<2||number==7?0:6-Math.Abs(7-number);
        public static double SiteValue(GameModel g,int vertex,int player)
        {
            var supply=new double[5];foreach(var v in g.vertices.Where(v=>v.owner==player))foreach(var h in g.AdjacentTiles(v.id))if(h.resource<5)supply[h.resource]+=Pips(h.number)*v.level;
            double value=0;foreach(var h in g.AdjacentTiles(vertex))if(h.resource<5)value+=Pips(h.number)*(supply[h.resource]==0?1.7:1.0)*(h.resource==2||h.resource==4?1.15:1);
            return value+(g.vertices[vertex].port!=-2?2:0);
        }
        static bool PotentialSite(GameModel g,int v)=>g.vertices[v].owner<0&&g.Edges(v).All(e=>g.vertices[g.Other(e,v)].owner<0);
        static double RoadValue(GameModel g,Road candidate)
        {
            // Breadth-first expansion estimates investment to the next legal building site.
            var distance=Enumerable.Repeat(99,g.vertices.Count).ToArray();var queue=new Queue<int>();
            foreach(int v in new[]{candidate.a,candidate.b}){distance[v]=0;queue.Enqueue(v);}
            double best=-10;
            while(queue.Count>0)
            {
                int v=queue.Dequeue(),d=distance[v];if(g.vertices[v].owner>=0&&g.vertices[v].owner!=g.current)continue;
                if(PotentialSite(g,v))best=Math.Max(best,SiteValue(g,v,g.current)/(1+d)+12.0/(1+d));
                if(d>=4)continue;
                foreach(var e in g.Edges(v).Where(e=>e.owner<0||e.owner==g.current)){int next=g.Other(e,v);if(distance[next]>d+1){distance[next]=d+1;queue.Enqueue(next);}}
            }
            return best;
        }
        public static bool AcceptTrade(GameModel g,int player,int[] offered,int[] requested)
        {
            if(!g.CanTrade(player,offered,requested))return false;
            double incoming=0,outgoing=0;
            for(int r=0;r<5;r++){incoming+=offered[r]*(g.players[player].stock[r]<2?1.6:1);outgoing+=requested[r]*(g.players[player].stock[r]-requested[r]<1?1.7:1);}
            return incoming>=outgoing;
        }
        public static void Step(GameModel g)
        {
            int actor=g.Actor;var p=g.players[actor];
            if(g.phase==Phase.SetupSettlement){var site=g.vertices.Where(v=>g.CanSettle(v.id)).OrderByDescending(v=>SiteValue(g,v.id,actor)).FirstOrDefault();if(site!=null)g.Settle(site.id);return;}
            if(g.phase==Phase.SetupRoad||g.phase==Phase.FreeRoads){var setupRoad=g.roads.Where(e=>g.CanRoad(e.id)).OrderByDescending(e=>RoadValue(g,e)).FirstOrDefault();if(setupRoad!=null)g.BuildRoad(setupRoad.id);else g.SkipFreeRoads();return;}
            if(g.phase==Phase.Discard)
            {
                int[] discard=new int[5],remaining=(int[])p.stock.Clone();for(int n=0;n<g.discardDue[actor];n++){int r=Enumerable.Range(0,5).OrderByDescending(x=>remaining[x]).First();remaining[r]--;discard[r]++;}g.Discard(discard);return;
            }
            if(g.phase==Phase.Robber)
            {
                var tile=g.hexes.Where(h=>h.id!=g.robber).OrderByDescending(h=>h.corners.Sum(v=>g.vertices[v].owner<0?0:g.vertices[v].owner==actor?-20:g.vertices[v].level*(2+g.VisibleScore(g.vertices[v].owner)))*Math.Max(1,Pips(h.number))).First();g.MoveRobber(tile.id);return;
            }
            if(g.phase==Phase.Steal){g.Steal(g.Victims().OrderByDescending(x=>g.VisibleScore(x)).ThenByDescending(g.Hand).First());return;}
            if(g.phase==Phase.Plenty){g.ChooseResource(Enumerable.Range(0,5).Where(r=>g.bank[r]>0).OrderBy(r=>p.stock[r]).First());return;}
            if(g.phase==Phase.Monopoly)
            {
                int r=Enumerable.Range(0,5).OrderByDescending(x=>g.vertices.Where(v=>v.owner>=0&&v.owner!=actor).Sum(v=>g.AdjacentTiles(v.id).Where(h=>h.resource==x).Sum(h=>Pips(h.number)*v.level))).First();g.ChooseResource(r);return;
            }
            if(g.phase==Phase.Roll)
            {
                bool blocked=g.hexes[g.robber].corners.Any(v=>g.vertices[v].owner==actor);
                if(blocked&&g.CanPlay(Development.Knight))g.Play(Development.Knight);else g.RollDice();return;
            }
            if(g.phase!=Phase.Main)return;
            var settlement=g.vertices.Where(v=>g.CanSettle(v.id)).OrderByDescending(v=>SiteValue(g,v.id,actor)).FirstOrDefault();
            var city=g.vertices.Where(v=>g.CanCity(v.id)).OrderByDescending(v=>SiteValue(g,v.id,actor)).FirstOrDefault();
            if(settlement!=null&&g.CanPay(GameModel.SettleCost)){g.Settle(settlement.id);return;}
            if(city!=null&&g.CanPay(GameModel.CityCost)){g.Upgrade(city.id);return;}
            foreach(var card in new[]{Development.Knight,Development.Plenty,Development.Roads,Development.Monopoly})if(g.CanPlay(card)&&g.Play(card))return;
            var road=g.roads.Where(e=>g.CanRoad(e.id)).OrderByDescending(e=>RoadValue(g,e)).FirstOrDefault();
            bool expand=road!=null&&settlement==null&&g.vertices.Count(v=>v.owner==actor)<7&&g.vertices.Count(v=>v.owner==actor&&v.level==1)<5;
            if(expand&&g.CanPay(GameModel.RoadCost)){g.BuildRoad(road.id);return;}
            if(g.deck.Count>0&&g.CanPay(GameModel.CardCost)){g.BuyCard();return;}
            int[] goal=settlement!=null?GameModel.SettleCost:city!=null?GameModel.CityCost:expand?GameModel.RoadCost:GameModel.CardCost;
            int need=Enumerable.Range(0,5).Where(r=>p.stock[r]<goal[r]&&g.bank[r]>0).DefaultIfEmpty(-1).First();
            if(need>=0)
            {
                int give=Enumerable.Range(0,5).Where(r=>r!=need&&p.stock[r]-goal[r]>=g.TradeRate(r)).OrderByDescending(r=>p.stock[r]-goal[r]).DefaultIfEmpty(-1).First();
                if(give>=0){g.BankTrade(give,need);return;}
            }
            g.EndTurn();
        }
    }
}
