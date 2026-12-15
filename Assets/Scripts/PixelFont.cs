using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace SkyIslands
{
    // A real bitmap typeface, including original Cyrillic glyphs. No system-font rendering.
    public sealed class PixelFont
    {
        readonly Dictionary<char,Texture2D> glyphs=new Dictionary<char,Texture2D>();
        readonly Dictionary<char,int> widths=new Dictionary<char,int>();
        public PixelFont()
        {
            Add('А',"01110/10001/10001/11111/10001/10001/10001");Add('Б',"11111/10000/10000/11110/10001/10001/11110");
            Add('В',"11110/10001/10001/11110/10001/10001/11110");Add('Г',"11111/10000/10000/10000/10000/10000/10000");
            Add('Д',"001110/001010/001010/001010/010010/111111/100001");Add('Е',"11111/10000/10000/11110/10000/10000/11111");
            Add('Ё',"01010/00000/11111/10000/11110/10000/11111");Add('Ж',"1001001/1001001/0101010/0011100/0101010/1001001/1001001");
            Add('З',"11110/00001/00001/01110/00001/00001/11110");Add('И',"10001/10011/10101/10101/11001/10001/10001");
            Add('Й',"01010/00100/10001/10011/10101/11001/10001");Add('К',"10001/10010/10100/11000/10100/10010/10001");
            Add('Л',"00111/01001/01001/01001/01001/10001/10001");Add('М',"10001/11011/10101/10101/10001/10001/10001");
            Add('Н',"10001/10001/10001/11111/10001/10001/10001");Add('О',"01110/10001/10001/10001/10001/10001/01110");
            Add('П',"11111/10001/10001/10001/10001/10001/10001");Add('Р',"11110/10001/10001/11110/10000/10000/10000");
            Add('С',"01111/10000/10000/10000/10000/10000/01111");Add('Т',"11111/00100/00100/00100/00100/00100/00100");
            Add('У',"10001/10001/10001/01111/00001/00001/11110");Add('Ф',"00100/01110/10101/10101/01110/00100/00100");
            Add('Х',"10001/10001/01010/00100/01010/10001/10001");Add('Ц',"100010/100010/100010/100010/100010/111111/000001");
            Add('Ч',"10001/10001/10001/01111/00001/00001/00001");Add('Ш',"1001001/1001001/1001001/1001001/1001001/1001001/1111111");
            Add('Щ',"10010010/10010010/10010010/10010010/10010010/11111111/00000001");Add('Ъ',"110000/010000/010000/011110/010001/010001/011110");
            Add('Ы',"1000001/1000001/1000001/1111001/1000101/1000101/1111001");Add('Ь',"10000/10000/10000/11110/10001/10001/11110");
            Add('Э',"11110/00001/00001/01111/00001/00001/11110");Add('Ю',"1001110/1010001/1010001/1110001/1010001/1010001/1001110");
            Add('Я',"01111/10001/10001/01111/00101/01001/10001");
            string latin="ABCEHKMOPTX";string mapped="АВСЕНКМОРТХ";for(int i=0;i<latin.Length;i++)Alias(latin[i],mapped[i]);
            Add('D',"11110/10001/10001/10001/10001/10001/11110");Add('F',"11111/10000/10000/11110/10000/10000/10000");Add('G',"01111/10000/10000/10111/10001/10001/01111");
            Add('I',"111/010/010/010/010/010/111");Add('J',"00111/00010/00010/00010/10010/10010/01100");Add('L',"10000/10000/10000/10000/10000/10000/11111");
            Add('N',"10001/11001/10101/10011/10001/10001/10001");Add('Q',"01110/10001/10001/10001/10101/10010/01101");Add('R',"11110/10001/10001/11110/10100/10010/10001");
            Add('S',"01111/10000/10000/01110/00001/00001/11110");Add('U',"10001/10001/10001/10001/10001/10001/01110");Add('V',"10001/10001/10001/10001/10001/01010/00100");
            Add('W',"10001/10001/10001/10101/10101/11011/10001");Add('Y',"10001/10001/01010/00100/00100/00100/00100");Add('Z',"11111/00001/00010/00100/01000/10000/11111");
            string[] nums={"01110/10001/10011/10101/11001/10001/01110","00100/01100/00100/00100/00100/00100/01110","01110/10001/00001/00010/00100/01000/11111","11110/00001/00001/01110/00001/00001/11110","00010/00110/01010/10010/11111/00010/00010","11111/10000/10000/11110/00001/00001/11110","01110/10000/10000/11110/10001/10001/01110","11111/00001/00010/00100/01000/01000/01000","01110/10001/10001/01110/10001/10001/01110","01110/10001/10001/01111/00001/00001/01110"};for(int i=0;i<10;i++)Add((char)('0'+i),nums[i]);
            Add(' ',"000/000/000/000/000/000/000");Add('.',"0/0/0/0/0/0/1");Add(',',"00/00/00/00/00/01/10");Add(':',"0/1/0/0/1/0/0");Add(';',"00/01/00/00/01/01/10");
            Add('-',"000/000/000/111/000/000/000");Alias('—','-');Alias('–','-');Add('+',"00000/00100/00100/11111/00100/00100/00000");Add('/',"00001/00001/00010/00100/01000/10000/10000");
            Add('!',"1/1/1/1/1/0/1");Add('?',"01110/10001/00001/00010/00100/00000/00100");Add('(',"001/010/100/100/100/010/001");Add(')',"100/010/001/001/001/010/100");
            Add('[',"111/100/100/100/100/100/111");Add(']',"111/001/001/001/001/001/111");
            Add('=',"00000/00000/11111/00000/11111/00000/00000");Add('|',"1/1/1/1/1/1/1");Add('·',"0/0/0/1/0/0/0");Add('→',"00000/00100/00010/11111/00010/00100/00000");Add('←',"00000/00100/01000/11111/01000/00100/00000");
            Add('↗',"01111/00011/00101/01001/10000/00000/00000");Add('↖',"11110/11000/10100/10010/00001/00000/00000");Add('↘',"00000/00000/10000/01001/00101/00011/01111");Add('↙',"00000/00000/00001/10010/10100/11000/11110");
            Add('№',"1001010/1101101/1011010/1001000/1001011/1001000/1001000");Alias('«','(');Alias('»',')');Alias('"','\'');
        }
        void Alias(char a,char b){if(glyphs.TryGetValue(b,out var t)){glyphs[a]=t;widths[a]=widths[b];}}
        void Add(char c,string pattern)
        {
            var rows=pattern.Split('/');int w=rows[0].Length;var t=new Texture2D(w,7,TextureFormat.RGBA32,false);t.filterMode=FilterMode.Point;t.wrapMode=TextureWrapMode.Clamp;
            for(int y=0;y<7;y++)for(int x=0;x<w;x++)t.SetPixel(x,6-y,rows[y][x]=='1'?Color.white:Color.clear);t.Apply();glyphs[c]=t;widths[c]=w;
        }
        float Measure(string s,int scale){float width=0;foreach(char c in s)width+=(widths.TryGetValue(c,out int w)?w:5)*scale+scale;return width;}
        List<string> Wrap(string value,int scale,float width,bool wrap)
        {
            var lines=new List<string>();var current=new StringBuilder();
            foreach(var raw in value.Split('\n'))
            {
                if(!wrap){lines.Add(raw);continue;}
                current.Clear();foreach(var word in raw.Split(' '))
                {
                    string candidate=current.Length==0?word:current+" "+word;
                    if(current.Length>0&&Measure(candidate,scale)>width){lines.Add(current.ToString());current.Clear();current.Append(word);}
                    else{if(current.Length>0)current.Append(' ');current.Append(word);}
                }
                lines.Add(current.ToString());
            }
            return lines;
        }
        public void Draw(Rect rect,string value,int size,Color color,TextAnchor alignment,bool wrap=true)
        {
            int scale=Mathf.Max(1,Mathf.RoundToInt(size/8f));string upper=value.ToUpperInvariant();
            var lines=Wrap(upper,scale,rect.width,wrap);
            // Fit actual bitmap advances, not the nominal GUI font size. In particular,
            // a centered two-line label must never protrude above a short button.
            while(scale>1&&(lines.Count*10*scale-3*scale>rect.height||lines.Exists(l=>Measure(l,scale)>rect.width)))
            {scale--;lines=Wrap(upper,scale,rect.width,wrap);}
            float lineHeight=10*scale,y=0;
            if(alignment==TextAnchor.MiddleCenter)y=Mathf.Max(0,(rect.height-lines.Count*lineHeight+3*scale)*.5f);
            var old=GUI.color;GUI.color=color;GUI.BeginGroup(rect);
            foreach(var line in lines)
            {
                if(y+7*scale>rect.height)break;
                float x=alignment==TextAnchor.MiddleCenter?Mathf.Max(0,(rect.width-Measure(line,scale))*.5f):0;
                foreach(char c in line){char k=glyphs.ContainsKey(c)?c:'?';var tex=glyphs[k];GUI.DrawTexture(new Rect(Mathf.Round(x),Mathf.Round(y),tex.width*scale,7*scale),tex);x+=(tex.width+1)*scale;}
                y+=lineHeight;
            }
            GUI.EndGroup();GUI.color=old;
        }
        public void Dispose(){foreach(var t in new HashSet<Texture2D>(glyphs.Values))Object.Destroy(t);}
    }
}
