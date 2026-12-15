using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace SkyIslands
{
    public partial class SkyGame
    {
        void DrawSidebar()
        {
            Panel(1194,130,386,851);float x=1214;bool active=HumanActive;
            Text(x,148,346,28,game.players[game.Actor].name,24,Teams[game.Actor]);
            if(game.die1>0||rollingUntil>0)
            {
                int a=rollingUntil>0?1+(int)(Time.time*21)%6:game.die1,b=rollingUntil>0?1+(int)(Time.time*17)%6:game.die2;
                Dice(x,190,a);Dice(x+58,190,b);Text(x+125,199,200,33,rollingUntil>0?"БРОСОК...":"СУММА "+(a+b),24);
            }
            else Text(x,197,346,45,game.IsSetup?"СТАРТОВАЯ РАССТАНОВКА":"ПЕРЕД БРОСКОМ",16,Muted);
            if(game.phase==Phase.Roll)
            {if(Button(x,251,346,46,"БРОСИТЬ КУБИКИ [SPACE]",active,ColorOf("376265")))rollingUntil=Time.time+.55f;}
            else Text(x,251,346,42,game.IsSetup?"2 ПОСЕЛЕНИЯ + 2 ДОРОГИ":game.phase==Phase.Main?"СТРОЙТЕ И ТОРГУЙТЕ":"ОБЯЗАТЕЛЬНОЕ ДЕЙСТВИЕ",16,Muted);
            if(game.phase==Phase.Discard){DrawDiscard(x);return;}
            if(game.phase==Phase.Robber||game.phase==Phase.SetupRoad||game.phase==Phase.SetupSettlement||game.phase==Phase.FreeRoads)
            {
                Text(x,327,346,160,PhaseHint(),18);
                if(tutorial)Text(x,515,346,235,game.IsSetup?"ПОДСКАЗКА\n\n6 и 8 выпадают чаще. Поселение у трёх участков даёт больше вариантов добычи.\n\nПосле второго поселения вы получите ресурсы от соседних участков.":"ПОДСКАЗКА\n\nРазбойник блокирует только один участок. Переместите его туда, где нет ваших построек.",16,Muted);
                DrawBottom(x);return;
            }
            if(game.phase==Phase.Steal)
            {
                Text(x,326,346,48,"У КОГО ВЗЯТЬ КАРТУ?",18);
                int n=0;foreach(int p in game.Victims()){int victim=p;if(Button(x,390+n++*64,346,49,ShortNames[p]+" / "+game.Hand(p)+" КАРТ",active,Teams[p]*.45f))Act(()=>game.Steal(victim));}DrawBottom(x);return;
            }
            if(game.phase==Phase.Plenty||game.phase==Phase.Monopoly)
            {
                Text(x,326,346,65,PhaseHint(),18);
                for(int r=0;r<5;r++){int resource=r;if(Button(x,413+r*57,346,44,GameModel.Resources[r]+(game.phase==Phase.Plenty?" / БАНК "+game.bank[r]:""),active&&(game.phase==Phase.Monopoly||game.bank[r]>0)))Act(()=>game.ChooseResource(resource));}DrawBottom(x);return;
            }
            string[] tabs={"СТРОИТЬ","ТОРГОВЛЯ","КАРТЫ"};for(int t=0;t<3;t++){int next=t;if(Button(x+t*117,310,112,39,tabs[t],active,tab==t?ColorOf("53606a"):Ink)){tab=next;buildMode=0;}}
            if(tab==0)DrawBuild(x,active);else if(tab==1)DrawTrade(x,active);else DrawCards(x,active);
            DrawBottom(x);
        }
        void DrawBuild(float x,bool active)
        {
            bool main=active&&game.phase==Phase.Main;
            if(BuildButton(x,372,"ДОРОГА [R]",GameModel.RoadCost,main&&game.CanPay(GameModel.RoadCost)&&game.roads.Any(e=>game.CanRoad(e.id)),buildMode==1))buildMode=buildMode==1?0:1;
            if(BuildButton(x,451,"ПОСЕЛЕНИЕ [S]",GameModel.SettleCost,main&&game.CanPay(GameModel.SettleCost)&&game.vertices.Any(v=>game.CanSettle(v.id)),buildMode==2))buildMode=buildMode==2?0:2;
            if(BuildButton(x,530,"ГОРОД [U]",GameModel.CityCost,main&&game.CanPay(GameModel.CityCost)&&game.vertices.Any(v=>game.CanCity(v.id)),buildMode==3))buildMode=buildMode==3?0:3;
            if(BuildButton(x,609,"КАРТА РАЗВИТИЯ",GameModel.CardCost,main&&game.CanPay(GameModel.CardCost)&&game.deck.Count>0,false))Act(()=>game.BuyCard());
            Text(x,704,346,72,"ФИГУРЫ В ЗАПАСЕ\nДороги "+(15-game.roads.Count(e=>e.owner==game.current))+" · Дома "+(5-game.vertices.Count(v=>v.owner==game.current&&v.level==1))+" · Города "+(4-game.vertices.Count(v=>v.owner==game.current&&v.level==2)),16,Muted);
        }
        bool BuildButton(float x,float y,string label,int[] cost,bool enabled,bool chosen)
        {
            bool hit=Button(x,y,346,67,"",enabled,chosen?ColorOf("426766"):ColorOf("324259"));Text(x+12,y+10,320,22,label,16,enabled?Cream:Muted);Cost(x+12,y+37,cost);return hit;
        }
        void DrawCards(float x,bool active)
        {
            if(demo||game.players[game.current].bot){Text(x,383,346,60,"РУКА КОМПЬЮТЕРА СКРЫТА",18,Muted);return;}
            var p=game.players[game.current];
            for(int c=0;c<4;c++)
            {
                var type=(Development)c;float y=375+c*83;
                if(Button(x,y,346,46,GameModel.CardNames[c]+" / "+p.cards[c],active&&game.CanPlay(type)))Act(()=>game.Play(type));
                Text(x+8,y+52,330,24,"НОВЫХ В ЭТОМ ХОДУ: "+p.fresh[c],12,Muted);
            }
            Text(x,722,346,63,"СКРЫТЫЕ ОЧКИ: "+p.cards[4]+"\nОдна карта за ход, кроме победных очков.",16,Muted);
        }
        void DrawTrade(float x,bool active)
        {
            bool main=active&&game.phase==Phase.Main;
            Text(x,369,346,24,"БАНК И ВАШИ ПОРТЫ",18);
            if(Button(x,407,151,42,game.TradeRate(give)+" "+GameModel.Resources[give],main))give=(give+1)%5;
            Text(x+159,418,24,24,"→");if(Button(x+194,407,152,42,"1 "+GameModel.Resources[take],main))take=(take+1)%5;
            if(Button(x,460,346,40,"ОБМЕНЯТЬ "+game.TradeRate(give)+":1",main&&give!=take&&game.players[game.current].stock[give]>=game.TradeRate(give)&&game.bank[take]>0))Act(()=>game.BankTrade(give,take));
            Text(x,523,346,24,"ОБМЕН С ИГРОКОМ",18);
            if(Button(x,558,346,39,ShortNames[tradePartner]+(game.players[tradePartner].bot?" / БОТ":" / ИГРОК"),main)){do{tradePartner=(tradePartner+1)%game.players.Length;}while(tradePartner==game.current);}
            Text(x,611,346,30,"ОТДАЮ         ПОЛУЧАЮ",16,Muted);
            for(int r=0;r<5;r++)
            {
                float y=641+r*29;Icon(x,y,r,22);
                int resource=r;if(Button(x+36,y,44,24,"-",main&&offer[r]>0))offer[r]--;
                Text(x+86,y+3,35,22,offer[r].ToString());if(Button(x+125,y,44,24,"+",main&&offer[r]<game.players[game.current].stock[r]))offer[r]++;
                if(Button(x+201,y,44,24,"-",main&&request[r]>0))request[r]--;Text(x+250,y+3,35,22,request[r].ToString());if(Button(x+299,y,44,24,"+",main&&request[r]<19))request[r]++;
            }
            if(Button(x,799,346,36,"ПРЕДЛОЖИТЬ ОБМЕН",main&&offer.Sum()>0&&request.Sum()>0))
            {
                if(!game.CanTrade(tradePartner,offer,request))game.message="Предложение невыполнимо или содержит одинаковые ресурсы с двух сторон.";
                else if(game.players[tradePartner].bot){if(BotPolicy.AcceptTrade(game,tradePartner,offer,request))Act(()=>game.Trade(tradePartner,offer,request));else game.message="Бот отклонил предложение. Измените условия.";}
                else tradeReply=tradePartner;
            }
        }
        void DrawDiscard(float x)
        {
            Text(x,327,346,65,"СБРОСИТЬ: "+discard.Sum()+" / "+game.discardDue[game.Actor]+"\nВыберите карты сами.",18);
            for(int r=0;r<5;r++)
            {
                float y=419+r*65;Icon(x,y+9,r,28);Text(x+40,y+14,113,24,GameModel.Resources[r],16);
                if(Button(x+161,y,45,44,"-",HumanActive&&discard[r]>0))discard[r]--;
                Text(x+215,y+10,48,30,discard[r].ToString(),24,null,true);
                if(Button(x+279,y,65,44,"+",HumanActive&&discard[r]<game.players[game.Actor].stock[r]&&discard.Sum()<game.discardDue[game.Actor]))discard[r]++;
            }
            if(Button(x,766,346,51,"ПОДТВЕРДИТЬ СБРОС",HumanActive&&discard.Sum()==game.discardDue[game.Actor]))Act(()=>game.Discard(discard));
            DrawBottom(x);
        }
        void DrawBottom(float x)
        {
            Text(x,851,346,55,game.message,14,Muted);
            if(Button(x,916,229,45,"ЗАВЕРШИТЬ ХОД [E]",HumanActive&&game.phase==Phase.Main))Act(()=>game.EndTurn());
            if(Button(x+241,916,105,45,"СВОДКА"))table=true;
        }
        void DrawMenu()
        {
            Panel(90,80,1420,840);Text(139,122,1150,70,"ЭФИР / КОЛОНИИ",48);Text(141,207,1200,40,"ПИКСЕЛЬНАЯ СТРАТЕГИЯ · БАЗОВЫЕ ПРАВИЛА CATAN · 3–4 ИГРОКА",18,Muted);
            if(setupMenu)
            {
                Text(142,282,900,35,"НАСТРОЙКА СТОЛА",24);
                if(Button(1050,273,170,47,"3 ИГРОКА",true,seatCount==3?ColorOf("376265"):Ink))seatCount=3;
                if(Button(1240,273,170,47,"4 ИГРОКА",true,seatCount==4?ColorOf("376265"):Ink))seatCount=4;
                for(int p=0;p<seatCount;p++)
                {
                    float y=350+p*92;Box(143,y,1268,77,Ink);Box(143,y,7,77,Teams[p]);Text(171,y+21,640,37,GameModel.Names[p],24,Teams[p]);
                    if(Button(1010,y+13,375,48,bots[p]?"КОМПЬЮТЕР":"ЛОКАЛЬНЫЙ ИГРОК"))bots[p]=!bots[p];
                }
                Text(145,746,1240,45,"Стартовый игрок определяется кубиками. Расстановка идёт туда и обратно. У каждого — два поселения и две дороги.",16,Muted);
                if(Button(145,817,365,54,"НАЗАД"))setupMenu=false;
                if(Button(533,817,877,54,"НАЧАТЬ ПАРТИЮ",true,ColorOf("376265")))Begin(false,bots.Take(seatCount).All(b=>b));
            }
            else
            {
                Text(145,292,735,135,"Освойте остров, соедините поселения и договоритесь о выгодном обмене. Два кубика меняют возможности каждого хода.\n\nПобеждает первый, кто наберёт 10 очков в свой ход.",18);
                if(Button(145,478,695,62,"НОВАЯ ПАРТИЯ [N]",true,ColorOf("376265")))setupMenu=true;
                if(Button(145,556,695,55,"ОБУЧЕНИЕ НА ПРАВИЛАХ ИГРЫ [T]"))Begin(true);
                if(Button(145,628,695,55,"ПРОДОЛЖИТЬ",File.Exists(GameSave.PathName)))LoadGame();
                if(Button(145,700,337,51,"ПРАВИЛА [F1]"))rules=true;
                if(Button(500,700,340,51,"ДЕМОНСТРАЦИЯ [D]"))Begin(false,true);
                if(Button(145,771,337,47,audioOn?"ЗВУК ВКЛ":"ЗВУК ВЫКЛ"))audioOn=!audioOn;
                if(Button(500,771,340,47,"ВЫЙТИ"))Application.Quit();
                Panel(940,305,470,400);Text(972,335,406,50,"В ЭТОЙ ВЕРСИИ",24,Gold);
                Text(972,402,406,260,"19 участков · 5 ресурсов\n\nПоселения и города на углах\nДороги на рёбрах\nОбмен с игроками и портами\nРазбойник и карты развития\nДорога и армия дают +2 очка\n\nВсе места можно отдать ботам.",16);
                Text(145,845,1240,40,menuMessage,16,Gold);
            }
        }
        void Modal(){Box(0,0,W,H,new Color(.02f,.03f,.06f,.95f));}
        void DrawHandoff()
        {
            Panel(390,285,820,415);Text(432,332,736,65,"ПЕРЕДАЙТЕ УПРАВЛЕНИЕ",32);
            Text(432,427,736,70,game.players[game.Actor].name,32,Teams[game.Actor]);Text(432,512,736,50,"Чужая рука скрыта. Продолжайте, когда игрок готов.",18,Muted);
            if(Button(432,603,736,54,"Я ГОТОВ [ENTER]",true,ColorOf("376265")))handoff=false;
        }
        void DrawTradeReply()
        {
            Panel(330,190,940,610);Text(373,230,854,42,"ПРЕДЛОЖЕНИЕ ДЛЯ "+ShortNames[tradeReply],24,Teams[tradeReply]);
            Text(373,296,854,35,"ОТ "+game.players[game.current].name,18,Muted);
            Text(373,366,854,30,"ВЫ ПОЛУЧИТЕ",18);Cost(373,407,offer);
            Text(373,477,854,30,"ВЫ ОТДАДИТЕ",18);Cost(373,518,request);
            Text(373,577,854,47,"Решение принимает игрок, которому адресован обмен.",16,Muted);
            if(Button(373,682,400,58,"ПРИНЯТЬ",true,ColorOf("376265"))){int partner=tradeReply;tradeReply=-1;Act(()=>game.Trade(partner,offer,request));handoff=true;}
            if(Button(800,682,425,58,"ОТКЛОНИТЬ")){tradeReply=-1;game.message="Предложение отклонено.";handoff=true;}
        }
        void DrawRules()
        {
            Modal();Panel(210,70,1180,860);Text(250,103,1100,59,"КОДЕКС / "+(rulePage+1)+" ИЗ 3",32,Gold);
            string[] pages={
                "ЦЕЛЬ И РАССТАНОВКА\n\n3 или 4 игрока. Победа — 10 очков в свой ход. Поселение даёт 1, город — 2. Длиннейшая дорога и крупнейшая армия — по 2. Победные карты скрыты.\n\nСтарт выбирается бросками кубиков. Игроки ставят по поселению и дороге по очереди, затем ещё по одному в обратном порядке. Рядом с любым поселением должен остаться один свободный перекрёсток. Второе поселение сразу приносит по одному ресурсу от каждого соседнего участка.\n\nВ свой ход бросьте два кубика. Каждый игрок получает ресурсы с участков, на которых выпала сумма: по 1 за поселение и по 2 за город. Разбойник блокирует один участок; пустыня не производит ничего. Точки под числом показывают вероятность: 6 и 8 встречаются чаще, 2 и 12 — реже.\n\nПосле броска можно строить и торговать в любом порядке, пока хватает ресурсов. Лимита в три действия больше нет.",
                "СТРОИТЕЛЬСТВО И ТОРГОВЛЯ\n\nДорога: дерево + кирпич. Продолжает вашу дорогу или начинается у вашего здания; чужое поселение прерывает связь.\nПоселение: дерево + кирпич + зерно + шерсть. Нужно свободное место вашей сети, минимум в двух рёбрах от любого здания.\nГород: 2 зерна + 3 руды. Заменяет ваше поселение. В запасе 15 дорог, 5 поселений и 4 города.\n\nБанк меняет 4 одинаковых ресурса на 1 другой. Здание на обычном порту даёт 3:1; на ресурсном — 2:1 для указанного ресурса. В банке по 19 карт каждого типа. Если добычи на всех не хватает, никто не получает этот ресурс; если получатель один — он получает остаток.\n\nВкладка ТОРГОВЛЯ позволяет предложить любое количество разных ресурсов другому игроку. Обмен требует его согласия; бот оценивает предложение. Подарки и обмен одинакового ресурса запрещены. Торговать между собой вне своего хода нельзя.\n\nСВОДКА показывает запас банка, длины дорог и разыгранных рыцарей.",
                "СЕМЁРКА, КАРТЫ И НАГРАДЫ\n\nПри 7 игроки с рукой больше семи карт выбирают и сбрасывают половину, округляя вниз. Затем активный игрок перемещает разбойника на другой участок и выбирает соседнего соперника, чтобы взять одну случайную карту.\n\nКарта развития стоит зерно + шерсть + руду. В колоде 14 рыцарей, 2 строительства дорог, 2 изобретения, 2 монополии и 5 победных очков. Одну карту можно разыграть до или после броска; купленные в этот ход ждут следующего. Победные очки действуют сразу, если дают победу.\n\nРыцарь перемещает разбойника без сброса карт. Дороги дают две бесплатные постройки. Изобретение берёт два ресурса из банка. Монополия забирает у соперников весь выбранный ресурс.\n\nДлиннейшая непрерывная дорога от 5 рёбер даёт +2. Ветвления не суммируются; одно ребро нельзя считать дважды. Чужое поселение разрывает маршрут. Армия от 3 разыгранных рыцарей даёт +2. При равенстве награда остаётся у владельца.\n\nИгра сохраняется после каждого действия. N — настройка партии, SPACE — кубики, R/S/U — стройка, E — конец хода, F1 — справочник."
            };
            Text(253,191,1094,627,pages[rulePage],18);
            if(Button(252,842,230,48,"← НАЗАД",rulePage>0))rulePage--;
            if(Button(499,842,230,48,"ДАЛЕЕ →",rulePage<2))rulePage++;
            if(Button(748,842,596,48,"ЗАКРЫТЬ [ESC]",true,ColorOf("376265")))rules=false;
        }
        void DrawTable()
        {
            Modal();Panel(250,85,1100,830);Text(288,120,1024,45,"СТОЛ / ОБЩАЯ ИНФОРМАЦИЯ",32);
            for(int p=0;p<game.players.Length;p++){float y=198+p*61;Text(289,y,450,35,game.players[p].name,18,Teams[p]);Text(756,y,550,35,"ДОРОГА "+game.LongestRoad(p)+" / РЫЦАРИ "+game.players[p].knights,18);}
            Text(289,470,1020,35,"БАНК / КАРТ РАЗВИТИЯ ОСТАЛОСЬ: "+game.deck.Count,18,Gold);
            for(int r=0;r<5;r++){Icon(290+r*200,522,r,25);Text(325+r*200,522,140,30,game.bank[r].ToString(),24);}
            Text(289,578,1020,64,"ДЛИННЕЙШАЯ ДОРОГА: "+(game.longestOwner<0?"НИ У КОГО":ShortNames[game.longestOwner])+"\nКРУПНЕЙШАЯ АРМИЯ: "+(game.armyOwner<0?"НИ У КОГО":ShortNames[game.armyOwner]),18);
            Text(289,671,1020,139,string.Join("\n",game.history.Take(5)),16,Muted);
            if(Button(289,835,1020,49,"ВЕРНУТЬСЯ К ПАРТИИ"))table=false;
        }
        void DrawWin()
        {
            Modal();Panel(350,270,900,440);Text(400,319,800,60,"ПОБЕДА / "+ShortNames[game.winner],40,Teams[game.winner]);
            Text(400,422,800,100,game.Score(game.winner)+" ОЧКОВ В СВОЙ ХОД\nРАУНДОВ: "+game.round+" · СКРЫТЫХ ОЧКОВ: "+game.players[game.winner].cards[4],24);
            if(Button(400,599,800,61,"НОВАЯ ПАРТИЯ",true,ColorOf("376265"))){menu=setupMenu=true;}
        }
    }
}
