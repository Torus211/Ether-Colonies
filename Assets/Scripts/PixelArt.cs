using System;
using UnityEngine;

namespace SkyIslands
{
    // Original raster artwork drawn on a 96 x 112 pixel grid. Point filtering only.
    public static class PixelArt
    {
        public static readonly Color32 Outline=new Color32(24,30,48,255);
        static Color32 C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
        class Canvas
        {
            public int w,h; public Color32[] p;
            public Canvas(int width,int height){w=width;h=height;p=new Color32[w*h];}
            public void Dot(int x,int y,Color32 c){if(x>=0&&y>=0&&x<w&&y<h)p[(h-1-y)*w+x]=c;}
            public void Rect(int x,int y,int width,int height,Color32 c){for(int a=x;a<x+width;a++)for(int b=y;b<y+height;b++)Dot(a,b,c);}
            public void Poly(int[] xy,Color32 c)
            {
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)
                {bool inside=false;for(int i=0,j=xy.Length-2;i<xy.Length;j=i,i+=2)if((xy[i+1]>y)!=(xy[j+1]>y)&&x<(float)(xy[j]-xy[i])*(y-xy[i+1])/(xy[j+1]-xy[i+1])+xy[i])inside=!inside;if(inside)Dot(x,y,c);}
            }
            public Texture2D Finish(){var t=new Texture2D(w,h,TextureFormat.RGBA32,false);t.filterMode=FilterMode.Point;t.wrapMode=TextureWrapMode.Clamp;t.SetPixels32(p);t.Apply();return t;}
        }
        public static Texture2D Island(int type,int owner,int level,int seed)
        {
            var c=new Canvas(96,112);var rand=new System.Random(seed*37+11);
            c.Poly(new[]{48,30,94,52,88,90,57,107,17,92,2,64},C("101b2c"));
            c.Poly(new[]{5,43,91,43,86,82,58,99,48,107,33,94,11,83},C("30354b"));
            c.Poly(new[]{8,47,48,68,48,101,33,91,14,80},C("4b4760"));
            c.Poly(new[]{48,68,88,46,83,80,58,96,48,101},C("262c44"));
            c.Poly(new[]{18,69,27,74,25,87,19,83},C("766379"));c.Rect(69,74,5,11,C("434360"));
            c.Poly(new[]{48,7,92,30,92,62,48,87,4,62,4,30},Outline);
            Color32[] top={C("74a875"),C("a0abb1"),C("c5a563"),C("9484b2")};
            c.Poly(new[]{48,10,89,32,89,60,48,83,7,60,7,32},top[type]);
            c.Poly(new[]{7,51,48,73,89,51,89,60,48,83,7,60},C(type==0?"456d50":type==1?"657683":type==2?"8a6c44":"645577"));
            c.Poly(new[]{48,13,85,32,48,53,11,32},C(type==0?"91be83":type==1?"bdc6c3":type==2?"e3c484":"b9a0cc"));
            for(int n=0;n<36;n++){int x=rand.Next(16,80),y=rand.Next(31,59);c.Rect(x,y,2,1,n%2==0?top[type]:C("d9d4ac"));}
            for(int n=0;n<4;n++)
            {
                int x=21+n*15,y=35+(n%2)*8;
                if(type==0){c.Rect(x-1,y+9,3,10,C("705046"));c.Poly(new[]{x,y-16,x-10,y+5,x+10,y+5},Outline);c.Poly(new[]{x,y-13,x-8,y+3,x+8,y+3},C("284b45"));c.Poly(new[]{x,y-18,x-7,y-2,x+7,y-2},C("397455"));c.Poly(new[]{x,y-18,x-4,y-5,x,y-7},C("6aa263"));}
                if(type==1){c.Poly(new[]{x-8,y+7,x-5,y-5,x+3,y-10,x+10,y+1,x+8,y+10},Outline);c.Poly(new[]{x-6,y+6,x-3,y-4,x+3,y-7,x+8,y+1,x+6,y+7},C("78899a"));c.Poly(new[]{x-3,y-4,x+3,y-7,x+6,y-1,x,y+2},C("d1dbd8"));}
                if(type==2){c.Rect(x-5,y-3,11,18,C("89603f"));for(int k=0;k<3;k++){c.Rect(x-3+k*3,y-1,1,13,C("f4da82"));c.Rect(x-4+k*3,y-3,3,5,C("f5c75d"));}c.Rect(x-5,y+16,12,2,C("634d3d"));}
                if(type==3){c.Poly(new[]{x,y-15,x+6,y-6,x+4,y+12,x-4,y+12,x-7,y-5},Outline);c.Poly(new[]{x,y-12,x+4,y-5,x+2,y+9,x-3,y+9,x-5,y-4},C("9a79d9"));c.Poly(new[]{x,y-12,x+1,y+5,x-3,y+9,x-5,y-4},C("d9c6ff"));}
            }
            if(owner>=0)
            {
                var team=C(owner==0?"67d9db":"f38c79");
                House(c,39,57,team);if(level==2){House(c,59,49,team);c.Rect(50,33,12,27,Outline);c.Rect(52,35,8,23,C("ece5cb"));c.Rect(50,31,12,5,team);c.Rect(55,40,3,5,C("53516b"));}
                c.Rect(74,42,2,23,Outline);c.Rect(76,43,12,8,team);c.Rect(76,43,12,2,C("fff0ce"));
                c.Poly(new[]{48,77,85,58,88,60,48,83,9,61,11,58},team);
            }
            c.Rect(45,91,3,4,C("9983bf"));c.Rect(42,96,2,2,C("d2b9f3"));
            return c.Finish();
        }
        public static Texture2D Building(int owner,int level,int specialty)
        {
            // The whole 96px canvas is intentional: no invisible margins that shrink
            // settlements to tiny decorations when rendered on the board.
            var c=new Canvas(96,96);var team=C(new[]{"6ee5df","ff9b79","f8cc6d","c19af4"}[owner%4]);
            var roof=C(new[]{"286c82","993f60","9b703c","654482"}[owner%4]);var wall=C("e9d7b5");
            c.Poly(new[]{9,69,48,57,87,69,87,77,48,89,9,77},C("10101d"));
            c.Poly(new[]{13,68,48,59,83,68,83,74,48,84,13,74},C("635268"));
            c.Poly(new[]{17,74,48,82,79,74,79,78,48,87,17,78},team);
            c.Rect(24,32,44,43,C("10101d"));c.Rect(27,35,38,37,wall);
            c.Rect(53,36,12,36,C("a694a1"));
            for(int y=42;y<68;y+=9){c.Rect(28,y,23,1,C("c1aa9f"));c.Rect(54,y+3,10,1,C("776777"));}
            c.Poly(new[]{18,37,46,7,74,37},C("10101d"));
            c.Poly(new[]{23,33,46,12,69,33},roof);
            c.Poly(new[]{23,33,46,12,43,32},team);
            for(int y=22;y<33;y+=5)c.Rect(43,y,11+(y-22),2,C("49859b"));
            c.Rect(20,35,51,4,C("10101d"));c.Rect(24,35,43,2,team);
            c.Rect(40,54,13,20,C("292039"));c.Rect(43,56,7,17,C("db9b55"));c.Rect(47,61,2,2,C("fff3a3"));
            c.Rect(30,45,7,9,C("30283f"));c.Rect(32,46,3,6,C("ffdc81"));
            c.Rect(56,45,7,9,C("30283f"));c.Rect(58,46,3,6,C("ffdc81"));
            c.Rect(76,22,3,49,C("10101d"));c.Rect(77,22,1,47,C("e4d5b8"));
            c.Rect(79,24,13,14,C("10101d"));c.Rect(79,25,11,10,team);c.Rect(79,25,10,2,C("fff0cf"));
            if(level==2)
            {
                c.Rect(9,23,18,48,C("10101d"));c.Rect(12,25,12,43,C("bbaec2"));c.Rect(12,25,4,43,C("eee3c8"));
                c.Rect(8,18,20,9,C("10101d"));c.Rect(10,20,16,4,team);
                for(int k=0;k<3;k++)c.Rect(9+k*7,12,5,9,C("e9d7b5"));
                c.Rect(17,33,4,8,C("34273e"));c.Rect(18,35,2,5,C("ffdc81"));
                c.Rect(17,51,4,8,C("34273e"));c.Rect(18,53,2,5,C("ffdc81"));
            }
            if(specialty==1){c.Rect(59,13,11,24,C("10101d"));c.Rect(62,15,5,18,C("b78172"));c.Rect(57,11,15,5,C("edc48b"));c.Rect(61,5,5,3,C("93819d"));}
            if(specialty==2){c.Rect(43,6,7,23,C("10101d"));c.Rect(45,9,3,17,C("68d6dd"));c.Rect(39,7,15,4,C("fff2b7"));c.Poly(new[]{46,0,51,5,46,10,41,5},C("a9fff1"));}
            return c.Finish();
        }
        public static Texture2D ResourceIcon(int type)
        {
            if(type==0)return Icon(0);if(type==2)return Icon(2);if(type==4)return Icon(1);
            var c=new Canvas(20,20);
            if(type==1){c.Rect(1,6,18,12,C("482c3d"));c.Rect(2,7,16,9,C("d47c62"));c.Rect(2,7,16,2,C("f6b480"));c.Rect(9,7,2,9,C("794254"));c.Rect(2,11,16,2,C("794254"));}
            else if(type==3){c.Rect(3,7,13,9,C("f3ebcf"));c.Rect(6,4,8,12,C("f3ebcf"));c.Rect(2,11,15,4,C("c4b4b9"));c.Rect(13,8,6,5,C("413950"));c.Rect(3,15,2,4,C("413950"));c.Rect(11,15,2,4,C("413950"));c.Rect(16,8,1,1,C("fff2c7"));}
            return c.Finish();
        }
        public static Texture2D TerrainHex(int type)
        {
            var c=new Canvas(96,112);var rng=new System.Random(733+type);
            string[] colors={"315d59","975d50","998151","6e8860","626c86","a18b73"};
            c.Poly(new[]{48,0,96,28,96,84,48,112,0,84,0,28},C("111725"));
            c.Poly(new[]{48,3,93,29,93,82,48,108,3,82,3,29},C(colors[type]));
            for(int n=0;n<95;n++){int x=rng.Next(9,87),y=rng.Next(23,89);if(Math.Abs(x-48)*.55f+Math.Abs(y-56)<49)c.Rect(x,y,2,1,C(type==5?"c5ac85":"81907c"));}
            for(int n=0;n<4;n++)
            {
                int x=23+(n%2)*48,y=31+(n/2)*43;
                if(type==0){c.Rect(x-1,y+5,3,10,C("a58164"));c.Poly(new[]{x,y-13,x-10,y+8,x+10,y+8},C("17383d"));c.Poly(new[]{x,y-13,x-7,y+4,x+7,y+4},C("6fa48b"));}
                else if(type==1){c.Rect(x-7,y-4,15,11,C("5c3a45"));c.Rect(x-5,y-5,13,8,C("e59a73"));c.Rect(x,y-5,2,8,C("99585b"));}
                else if(type==2){for(int k=0;k<3;k++){c.Rect(x-6+k*5,y-8,2,18,C("ecd48c"));c.Rect(x-8+k*5,y-8,6,3,C("f5c165"));}}
                else if(type==3){c.Rect(x-7,y-3,12,8,C("ede5c9"));c.Rect(x+4,y-1,5,5,C("41394b"));c.Rect(x-5,y+5,2,3,C("41394b"));c.Rect(x+1,y+5,2,3,C("41394b"));}
                else if(type==4){c.Poly(new[]{x,y-12,x-12,y+9,x+12,y+9},C("343c57"));c.Poly(new[]{x,y-12,x-8,y+6,x+3,y+6},C("afbbbf"));c.Poly(new[]{x,y-12,x-4,y-3,x+5,y-3},C("ede2cc"));}
                else c.Rect(x-7,y,14,2,C("dbc395"));
            }
            return c.Finish();
        }
        static void House(Canvas c,int x,int y,Color32 roof)
        {
            c.Rect(x-9,y-11,19,19,Outline);c.Rect(x-7,y-9,15,15,C("f2ddae"));c.Poly(new[]{x,y-23,x-13,y-10,x+13,y-10},Outline);c.Poly(new[]{x,y-20,x-10,y-11,x+10,y-11},roof);c.Rect(x-2,y-1,4,8,C("725767"));c.Rect(x+4,y-6,3,3,C("6599ab"));c.Rect(x-7,y+7,15,2,C("9b7b66"));
        }
        public static Texture2D Cloud()
        {
            var c=new Canvas(64,24);var color=C("293c57");c.Rect(8,10,48,10,color);c.Rect(15,5,22,15,color);c.Rect(29,1,16,19,color);c.Rect(2,14,60,5,color);c.Rect(13,20,40,3,C("23344c"));return c.Finish();
        }
        public static Texture2D Icon(int type)
        {
            var c=new Canvas(20,20);
            if(type==0){c.Rect(8,10,4,9,C("ad7958"));c.Poly(new[]{10,0,0,12,20,12},C("79bc82"));c.Poly(new[]{10,3,3,15,17,15},C("4d8a68"));}
            if(type==1){c.Poly(new[]{3,6,10,1,17,6,19,15,11,19,1,15},C("9cabb9"));c.Poly(new[]{3,6,10,1,14,5,8,10},C("d7ded6"));}
            if(type==2){c.Rect(9,3,2,17,C("b89357"));for(int k=0;k<3;k++){c.Rect(4,3+k*4,5,3,C("f1c875"));c.Rect(11,1+k*4,5,3,C("ffe2a1"));}}
            if(type==3){c.Poly(new[]{10,0,18,8,13,18,6,19,2,8},C("9e81dc"));c.Poly(new[]{10,0,10,14,6,19,2,8},C("ddcaff"));}
            return c.Finish();
        }
    }
}
