using System;
using System.Collections.Generic;
using System.Linq;

namespace SkyIslands
{
    public enum Phase { SetupSettlement, SetupRoad, Roll, Main, Discard, Robber, Steal, FreeRoads, Plenty, Monopoly, Finished }
    public enum Development { Knight, Roads, Plenty, Monopoly, Victory }
    [Serializable] public class HexTile { public int id,q,r,resource,number; public int[] corners; }
    [Serializable] public class Junction { public int id,x,y,owner=-1,level,port=-2; }
    [Serializable] public class Road { public int id,a,b,owner=-1; }
    [Serializable] public class Captain
    {
        public string name; public bool bot; public int[] stock=new int[5],cards=new int[5],fresh=new int[5];
        public int knights; public bool playedCard;
        public Captain(string n,bool ai){name=n;bot=ai;}
    }
    /// <summary>Serializable, engine-independent implementation of the CATAN base game.
    /// Geometry uses an integer lattice; saves retain RNG state, hidden cards and pending phases.</summary>
    [Serializable] public class GameModel
    {
        public const int Goal=10;
        public static readonly string[] Resources={"Дерево","Кирпич","Зерно","Шерсть","Руда"};
        public static readonly string[] CardNames={"Рыцарь","Строительство дорог","Изобретение","Монополия","Победное очко"};
        public static readonly string[] Names={"Гильдия Маяка","Орден Заката","Союз Янтаря","Лига Сирени"};
        public static readonly int[] RoadCost={1,1,0,0,0},SettleCost={1,1,1,1,0},CityCost={0,0,2,0,3},CardCost={0,0,1,1,1};
        public int version=4,seed,current,first,round=1,turn=1,winner=-1,robber,die1,die2,lastSetup=-1,setupIndex;
        public int longestOwner=-1,armyOwner=-1,freeRoads,plentyLeft,discardPlayer=-1;
        public int[] bank={19,19,19,19,19},setupOrder,discardDue;
        public uint randomState;
        public Phase phase=Phase.SetupSettlement,afterRobber=Phase.Main;
        public List<HexTile> hexes=new List<HexTile>();
        public List<Junction> vertices=new List<Junction>();
        public List<Road> roads=new List<Road>();
        public List<int> deck=new List<int>();
        public Captain[] players;
        public string message="Выберите место для первого поселения.";
        public List<string> history=new List<string>();
        [field:NonSerialized] public event Action Changed;
        public int Actor=>phase==Phase.Discard?discardPlayer:current;
        public int Hand(int p)=>players[p].stock.Sum();
        public bool IsSetup=>phase==Phase.SetupSettlement||phase==Phase.SetupRoad;
        public int NextRandom(int max)
        {
            if(max<=0)throw new ArgumentOutOfRangeException(nameof(max));
            // Xorshift32 with rejection sampling avoids modulo bias, including the dice.
            uint bound=(uint)max,limit=uint.MaxValue-uint.MaxValue%bound,value;
            do{uint x=randomState==0?0x9e3779b9u:randomState;x^=x<<13;x^=x>>17;x^=x<<5;randomState=x;value=x-1;}while(value>=limit);
            return (int)(value%bound);
        }
        void Shuffle<T>(IList<T> list){for(int i=list.Count-1;i>0;i--){int j=NextRandom(i+1);T t=list[i];list[i]=list[j];list[j]=t;}}
        public static GameModel New(int seed,bool[] bots)
        {
            if(bots==null||bots.Length<3||bots.Length>4)throw new ArgumentException("Base game requires 3 or 4 players.");
            var g=new GameModel{seed=seed,randomState=unchecked((uint)seed)^0x9e3779b9u,players=bots.Select((b,i)=>new Captain(Names[i],b)).ToArray(),discardDue=new int[bots.Length]};
            g.GenerateBoard();
            g.deck.AddRange(Enumerable.Repeat(0,14));g.deck.AddRange(Enumerable.Repeat(1,2));g.deck.AddRange(Enumerable.Repeat(2,2));g.deck.AddRange(Enumerable.Repeat(3,2));g.deck.AddRange(Enumerable.Repeat(4,5));g.Shuffle(g.deck);
            // Everyone rolls; tied leaders reroll until a unique starting player remains.
            var candidates=Enumerable.Range(0,bots.Length).ToList();
            while(candidates.Count>1){var rolls=candidates.Select(p=>new[]{p,g.NextRandom(6)+g.NextRandom(6)+2}).ToList();int high=rolls.Max(x=>x[1]);candidates=rolls.Where(x=>x[1]==high).Select(x=>x[0]).ToList();}
            g.first=g.current=candidates[0];var order=Enumerable.Range(0,bots.Length).Select(i=>(g.first+i)%bots.Length).ToArray();g.setupOrder=order.Concat(order.Reverse()).ToArray();
            g.Note(g.players[g.first].name+" начинает: поставьте поселение на свободном перекрёстке.");return g;
        }
        void GenerateBoard()
        {
            var terrain=new List<int>();int[] counts={4,3,4,4,3,1};for(int r=0;r<6;r++)terrain.AddRange(Enumerable.Repeat(r,counts[r]));Shuffle(terrain);
            var lookup=new Dictionary<string,int>();int[] dx={1,0,-1,-1,0,1},dy={1,2,1,-1,-2,-1};
            for(int r=-2;r<=2;r++)for(int q=-2;q<=2;q++)if(Math.Abs(q+r)<=2)
            {
                var h=new HexTile{id=hexes.Count,q=q,r=r,resource=terrain[hexes.Count],corners=new int[6]};
                for(int k=0;k<6;k++)
                {
                    int x=2*q+r+dx[k],y=3*r+dy[k];string key=x+","+y;
                    if(!lookup.TryGetValue(key,out int v)){v=vertices.Count;lookup[key]=v;vertices.Add(new Junction{id=v,x=x,y=y});}h.corners[k]=v;
                }
                hexes.Add(h);if(h.resource==5)robber=h.id;
            }
            foreach(var h in hexes)for(int k=0;k<6;k++){int a=h.corners[k],b=h.corners[(k+1)%6];if(!roads.Any(e=>(e.a==a&&e.b==b)||(e.a==b&&e.b==a)))roads.Add(new Road{id=roads.Count,a=a,b=b});}
            // Official alphabetical spiral (A..R), skipping the desert.
            // The shuffled terrain varies between seeds.
            int[] numbers={5,2,6,3,8,10,9,12,11,4,8,10,9,4,5,6,3,11};
            var spiral=new List<HexTile>();int[,] dirs={{0,1},{-1,1},{-1,0},{0,-1},{1,-1},{1,0}};
            for(int radius=2;radius>=1;radius--){int q=radius,r=-radius;for(int d=0;d<6;d++)for(int n=0;n<radius;n++){spiral.Add(hexes.First(h=>h.q==q&&h.r==r));q+=dirs[d,0];r+=dirs[d,1];}}
            spiral.Add(hexes.First(h=>h.q==0&&h.r==0));int at=0;foreach(var h in spiral)if(h.resource!=5)h.number=numbers[at++];
            var coast=roads.Where(e=>hexes.Count(h=>h.corners.Contains(e.a)&&h.corners.Contains(e.b))==1).ToList();
            var boundary=new List<Road>();int start=coast.Min(e=>Math.Min(e.a,e.b)),vtx=start;Road previous=null;
            do{var edge=coast.First(e=>e!=previous&&(e.a==vtx||e.b==vtx));boundary.Add(edge);vtx=edge.a==vtx?edge.b:edge.a;previous=edge;}while(vtx!=start);
            var ports=new List<int>{-1,-1,-1,-1,0,1,2,3,4};Shuffle(ports);int[] positions={0,3,7,10,13,17,20,23,27};
            for(int i=0;i<9;i++){var e=boundary[positions[i]];vertices[e.a].port=vertices[e.b].port=ports[i];}
        }
        public IEnumerable<Road> Edges(int vertex)=>roads.Where(e=>e.a==vertex||e.b==vertex);
        public int Other(Road e,int v)=>e.a==v?e.b:e.a;
        public IEnumerable<HexTile> AdjacentTiles(int vertex)=>hexes.Where(h=>h.corners.Contains(vertex));
        public bool CanPay(int[] cost,int p=-1)=>ValidBundle(cost)&&(p<0?players[current]:players[p]).stock.Zip(cost,(a,b)=>a>=b).All(x=>x);
        static bool ValidBundle(int[] b)=>b!=null&&b.Length==5&&b.All(x=>x>=0&&x<=95);
        void Pay(int[] cost){for(int r=0;r<5;r++){players[current].stock[r]-=cost[r];bank[r]+=cost[r];}}
        public void Note(string text){message=text;history.Insert(0,text);if(history.Count>30)history.RemoveAt(30);Changed?.Invoke();}
        bool Fail(string reason){message=reason;return false;}
        public bool CanSettle(int id)
        {
            if(id<0||id>=vertices.Count||winner>=0||vertices.Count(v=>v.owner==current&&v.level==1)>=5)return false;
            var v=vertices[id];if(v.owner>=0||Edges(id).Any(e=>vertices[Other(e,id)].owner>=0))return false;
            return phase==Phase.SetupSettlement||(phase==Phase.Main&&Edges(id).Any(e=>e.owner==current));
        }
        public bool Settle(int id)
        {
            if(!CanSettle(id))return Fail("Нужно свободное место: минимум два ребра до любого поселения и своя дорога.");
            bool setup=phase==Phase.SetupSettlement;if(!setup&&!CanPay(SettleCost))return Fail("Не хватает ресурсов для поселения.");
            var v=vertices[id];v.owner=current;v.level=1;
            if(setup){lastSetup=id;if(setupIndex>=players.Length)foreach(var h in AdjacentTiles(id))if(h.resource<5&&bank[h.resource]>0){bank[h.resource]--;players[current].stock[h.resource]++;}phase=Phase.SetupRoad;}
            else Pay(SettleCost);
            RecalculateAwards();CheckWin();Note(setup?"Теперь выберите ребро для стартовой дороги.":"Поселение построено: +1 очко.");return true;
        }
        public bool CanRoad(int id)
        {
            if(id<0||id>=roads.Count||winner>=0||roads[id].owner>=0||roads.Count(e=>e.owner==current)>=15)return false;
            var e=roads[id];if(phase==Phase.SetupRoad)return e.a==lastSetup||e.b==lastSetup;
            if(phase!=Phase.Main&&phase!=Phase.FreeRoads)return false;
            return new[]{e.a,e.b}.Any(v=>vertices[v].owner==current||(vertices[v].owner<0&&Edges(v).Any(n=>n.owner==current)));
        }
        public bool BuildRoad(int id)
        {
            if(!CanRoad(id))return Fail("Дорога должна продолжать вашу сеть; через чужое поселение строить нельзя.");
            bool setup=phase==Phase.SetupRoad,free=phase==Phase.FreeRoads;if(!setup&&!free&&!CanPay(RoadCost))return Fail("Для дороги нужны дерево и кирпич.");
            roads[id].owner=current;if(!setup&&!free)Pay(RoadCost);
            if(setup){setupIndex++;if(setupIndex==setupOrder.Length){current=first;phase=Phase.Roll;}else{current=setupOrder[setupIndex];phase=Phase.SetupSettlement;}}
            if(free){freeRoads--;if(freeRoads==0||!roads.Any(e=>CanRoad(e.id)))phase=afterRobber;}
            RecalculateAwards();CheckWin();Note(setup?(IsSetup?players[current].name+": выберите стартовое поселение.":"Расстановка завершена. Бросьте два кубика."):"Дорога построена.");return true;
        }
        public bool CanCity(int v)=>phase==Phase.Main&&winner<0&&v>=0&&v<vertices.Count&&vertices[v].owner==current&&vertices[v].level==1&&vertices.Count(n=>n.owner==current&&n.level==2)<4;
        public bool Upgrade(int id){if(!CanCity(id)||!CanPay(CityCost))return Fail("Город требует своё поселение, 2 зерна и 3 руды.");vertices[id].level=2;Pay(CityCost);CheckWin();Note("Поселение улучшено: город приносит два ресурса и два очка.");return true;}
        public bool RollDice(){if(phase!=Phase.Roll||winner>=0)return Fail("Кубики уже брошены.");return ResolveRoll(NextRandom(6)+1,NextRandom(6)+1);}
        public bool ResolveRoll(int a,int b)
        {
            if(phase!=Phase.Roll||winner>=0||a<1||a>6||b<1||b>6)return false;die1=a;die2=b;int sum=a+b;
            if(sum==7){for(int p=0;p<players.Length;p++)discardDue[p]=Hand(p)>7?Hand(p)/2:0;afterRobber=Phase.Main;AdvanceDiscard();Note("Выпало 7: сбросьте половину руки, если карт больше семи, затем переместите разбойника.");return true;}
            var owed=new int[players.Length,5];foreach(var h in hexes.Where(t=>t.number==sum&&t.id!=robber&&t.resource<5))foreach(int v in h.corners){var n=vertices[v];if(n.owner>=0)owed[n.owner,h.resource]+=n.level;}
            for(int r=0;r<5;r++)
            {
                int total=0,recipients=0,last=-1;for(int p=0;p<players.Length;p++){total+=owed[p,r];if(owed[p,r]>0){recipients++;last=p;}}
                if(total<=bank[r]){for(int p=0;p<players.Length;p++){players[p].stock[r]+=owed[p,r];bank[r]-=owed[p,r];}}
                else if(recipients==1){players[last].stock[r]+=bank[r];bank[r]=0;}
            }
            phase=Phase.Main;Note("Кубики: "+a+" + "+b+" = "+sum+". Все владельцы соседних поселений получили доход.");return true;
        }
        void AdvanceDiscard(){discardPlayer=Array.FindIndex(discardDue,x=>x>0);phase=discardPlayer>=0?Phase.Discard:Phase.Robber;}
        public bool Discard(int[] bundle)
        {
            if(phase!=Phase.Discard||!ValidBundle(bundle)||bundle.Sum()!=discardDue[discardPlayer]||!CanPay(bundle,discardPlayer))return Fail("Выберите ровно указанное количество карт для сброса.");
            for(int r=0;r<5;r++){players[discardPlayer].stock[r]-=bundle[r];bank[r]+=bundle[r];}discardDue[discardPlayer]=0;AdvanceDiscard();Note(phase==Phase.Discard?players[discardPlayer].name+": выберите карты для сброса.":"Выберите другой участок для разбойника.");return true;
        }
        public int[] Victims()=>hexes[robber].corners.Select(v=>vertices[v].owner).Where(p=>p>=0&&p!=current&&Hand(p)>0).Distinct().ToArray();
        public bool MoveRobber(int tile)
        {
            if(phase!=Phase.Robber||tile<0||tile>=hexes.Count||tile==robber)return Fail("Разбойника нужно переставить на другой участок.");robber=tile;
            phase=Victims().Length>0?Phase.Steal:afterRobber;CheckWin();Note(phase==Phase.Steal?"Выберите соседа: заберите одну случайную карту.":"Разбойник блокирует добычу на выбранном участке.");return true;
        }
        public bool Steal(int p)
        {
            if(phase!=Phase.Steal||!Victims().Contains(p))return false;int ticket=NextRandom(Hand(p));
            for(int r=0;r<5;r++){ticket-=players[p].stock[r];if(ticket<0){players[p].stock[r]--;players[current].stock[r]++;break;}}
            phase=afterRobber;CheckWin();Note("Получена одна случайная карта от "+players[p].name+".");return true;
        }
        public int TradeRate(int resource,int p=-1)
        {
            if(p<0)p=current;var owned=vertices.Where(v=>v.owner==p).ToList();return owned.Any(v=>v.port==resource)?2:owned.Any(v=>v.port==-1)?3:4;
        }
        public bool BankTrade(int give,int take)
        {
            if(phase!=Phase.Main||give<0||give>4||take<0||take>4||give==take||bank[take]<1)return Fail("Выберите разные ресурсы; получаемая карта должна быть в банке.");
            int rate=TradeRate(give);if(players[current].stock[give]<rate)return Fail("Не хватает карт для обмена.");players[current].stock[give]-=rate;bank[give]+=rate;bank[take]--;players[current].stock[take]++;Note("Обмен с банком "+rate+":1 завершён.");return true;
        }
        public bool CanTrade(int other,int[] give,int[] receive)=>phase==Phase.Main&&other>=0&&other<players.Length&&other!=current&&ValidBundle(give)&&ValidBundle(receive)&&give.Sum()>0&&receive.Sum()>0&&!give.Zip(receive,(a,b)=>a>0&&b>0).Any(x=>x)&&CanPay(give)&&CanPay(receive,other);
        // Caller obtains explicit acceptance from the other human, or the bot policy.
        public bool Trade(int other,int[] give,int[] receive)
        {
            if(!CanTrade(other,give,receive))return Fail("Обмен недоступен: проверьте обе стороны предложения.");
            for(int r=0;r<5;r++){players[current].stock[r]+=receive[r]-give[r];players[other].stock[r]+=give[r]-receive[r];}Note("Обмен с "+players[other].name+" завершён.");return true;
        }
        public bool BuyCard()
        {
            if(phase!=Phase.Main||deck.Count==0||!CanPay(CardCost))return Fail("Нужны зерно, шерсть и руда; колода не должна быть пустой.");
            int card=deck[deck.Count-1];deck.RemoveAt(deck.Count-1);players[current].cards[card]++;players[current].fresh[card]++;Pay(CardCost);CheckWin();Note("Карта развития куплена. Тип виден только владельцу.");return true;
        }
        public bool CanPlay(Development card)
        {
            var p=players[current];return winner<0&&(phase==Phase.Roll||phase==Phase.Main)&&card!=Development.Victory&&!p.playedCard&&p.cards[(int)card]>p.fresh[(int)card];
        }
        public bool Play(Development card)
        {
            if(!CanPlay(card))return Fail("Одна карта развития за ход. Купленную в этот ход разыграть нельзя.");
            if(card==Development.Roads&&(roads.Count(e=>e.owner==current)>=15||!HasRoadLocation()))return Fail("Нет доступного ребра или закончились дороги.");
            if(card==Development.Plenty&&bank.Sum()==0)return Fail("Банк пуст.");
            var p=players[current];p.cards[(int)card]--;p.playedCard=true;afterRobber=phase;
            if(card==Development.Knight){p.knights++;phase=Phase.Robber;RecalculateAwards();CheckWin();}
            else if(card==Development.Roads){freeRoads=Math.Min(2,15-roads.Count(e=>e.owner==current));phase=Phase.FreeRoads;}
            else if(card==Development.Plenty){plentyLeft=Math.Min(2,bank.Sum());phase=Phase.Plenty;}
            else if(card==Development.Monopoly)phase=Phase.Monopoly;
            Note("Разыграна карта: "+CardNames[(int)card]+".");return true;
        }
        bool HasRoadLocation(){var previous=phase;phase=Phase.Main;bool yes=roads.Any(e=>CanRoad(e.id));phase=previous;return yes;}
        public bool ChooseResource(int resource)
        {
            if(resource<0||resource>4)return false;
            if(phase==Phase.Plenty){if(bank[resource]==0)return Fail("В банке нет этого ресурса.");bank[resource]--;players[current].stock[resource]++;if(--plentyLeft==0)phase=afterRobber;}
            else if(phase==Phase.Monopoly){for(int p=0;p<players.Length;p++)if(p!=current){players[current].stock[resource]+=players[p].stock[resource];players[p].stock[resource]=0;}phase=afterRobber;}
            else return false;Note("Выбран ресурс: "+Resources[resource]+".");return true;
        }
        public bool SkipFreeRoads(){if(phase!=Phase.FreeRoads||roads.Any(e=>CanRoad(e.id)))return false;freeRoads=0;phase=afterRobber;Note("Строительство бесплатных дорог завершено.");return true;}
        public bool EndTurn()
        {
            if(phase!=Phase.Main||winner>=0)return false;CheckWin();if(winner>=0)return false;
            current=(current+1)%players.Length;turn++;if(current==first)round++;die1=die2=0;players[current].playedCard=false;Array.Clear(players[current].fresh,0,5);phase=Phase.Roll;CheckWin();Note("Ход: "+players[current].name+". Бросьте кубики.");return true;
        }
        public int VisibleScore(int p)=>vertices.Where(v=>v.owner==p).Sum(v=>v.level)+(longestOwner==p?2:0)+(armyOwner==p?2:0);
        public int Score(int p)=>VisibleScore(p)+players[p].cards[(int)Development.Victory];
        void CheckWin(){if(!IsSetup&&phase!=Phase.SetupRoad&&Score(current)>=Goal){winner=current;phase=Phase.Finished;}}
        public int LongestRoad(int p)
        {
            var own=roads.Where(e=>e.owner==p).ToArray();if(own.Length==0)return 0;
            // Exact longest edge-simple trail, maximum 15 pieces. Junctions may be revisited
            // in a loop; edges cannot. Opposing buildings terminate a path.
            int best=0;
            foreach(int start in own.SelectMany(e=>new[]{e.a,e.b}).Distinct())best=Math.Max(best,WalkRoad(start,p,0,own));return best;
        }
        int WalkRoad(int vertex,int p,int used,Road[] own)
        {
            if(used!=0&&vertices[vertex].owner>=0&&vertices[vertex].owner!=p)return 0;int best=0;
            for(int i=0;i<own.Length;i++)if((used&(1<<i))==0&&(own[i].a==vertex||own[i].b==vertex))best=Math.Max(best,1+WalkRoad(Other(own[i],vertex),p,used|(1<<i),own));return best;
        }
        static int Award(int[] values,int previous,int minimum)
        {
            int max=values.Max();if(max<minimum)return -1;if(previous>=0&&values[previous]==max)return previous;var tied=Enumerable.Range(0,values.Length).Where(p=>values[p]==max).ToArray();return tied.Length==1?tied[0]:-1;
        }
        public void RecalculateAwards(){longestOwner=Award(Enumerable.Range(0,players.Length).Select(LongestRoad).ToArray(),longestOwner,5);armyOwner=Award(players.Select(p=>p.knights).ToArray(),armyOwner,3);}
        public void BotStep()=>BotPolicy.Step(this);
        public string Validate()
        {
            if(version!=4||players==null||players.Length<3||players.Length>4||current<0||current>=players.Length||first<0||first>=players.Length)return "Invalid players/version";
            if(hexes==null||hexes.Count!=19||vertices==null||vertices.Count!=54||roads==null||roads.Count!=72||bank==null||bank.Length!=5||bank.Any(x=>x<0||x>19))return "Invalid board/bank";
            if(players.Any(p=>p==null||!ValidBundle(p.stock)||p.cards==null||p.cards.Length!=5||p.fresh==null||p.fresh.Length!=5||p.cards.Any(x=>x<0)||p.fresh.Where((n,i)=>n<0||n>p.cards[i]).Any()))return "Invalid hand";
            for(int r=0;r<5;r++)if(bank[r]+players.Sum(p=>p.stock[r])!=19)return "Resource conservation violated";
            if(vertices.Where((v,i)=>v==null||v.id!=i||v.owner < -1||v.owner>=players.Length||v.level<0||v.level>2||(v.owner==-1)!=(v.level==0)).Any())return "Invalid building";
            if(roads.Where((e,i)=>e==null||e.id!=i||e.a<0||e.b<0||e.a>=54||e.b>=54||e.a==e.b||e.owner < -1||e.owner>=players.Length).Any())return "Invalid road";
            if(hexes.Where((h,i)=>h==null||h.id!=i||h.resource<0||h.resource>5||h.corners==null||h.corners.Length!=6||h.corners.Any(v=>v<0||v>=54)).Any())return "Invalid terrain";
            if(robber<0||robber>=19||!Enum.IsDefined(typeof(Phase),phase)||afterRobber!=Phase.Roll&&afterRobber!=Phase.Main||discardDue==null||discardDue.Length!=players.Length||phase==Phase.Discard&&(discardPlayer<0||discardPlayer>=players.Length)||setupOrder==null||setupOrder.Length!=players.Length*2||setupOrder.Any(p=>p<0||p>=players.Length)||setupIndex<0||setupIndex>setupOrder.Length||deck==null||deck.Any(c=>c<0||c>4))return "Invalid phase";
            return null;
        }
    }
}
