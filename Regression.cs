using System;
public class Tests{
 static int n;
 static void Check(bool good,string msg){if(!good)throw new Exception(msg); n++; }
 public static void Main(){
 var b=new PocketItems();
 string ru="Класс предмета: Кольца\nРедкость: Редкий\nЛедяное око\nКольцо с рубином\n--------\nУровень предмета: 10\n--------\n+14 к максимуму здоровья";
 string en="Item Class: One Hand Swords\r\nRarity: Magic\r\nPrecise Broadsword\r\n--------\r\nPhysical Damage: 9-12\r\n--------\r\n+21 to Accuracy Rating";
 Check(b.Summary()=="","empty");
 Check(b.Add(ru)==1,"ru");
 Check(b.Add("  "+ru.Replace("\n","\r\n")+"\r\n")==0,"duplicate");
 Check(b.Add(en)==1,"en");
 Check(b.Add("\ufeff"+ru)==0,"ru bom");
 Check(b.Add("\t \ufeff \ufeff"+en)==0,"en bom");
 Check(b.Add("\ufeff")==-1,"only bom");
 Check(b.Add("\r\n\t ")==-1,"only whitespace");
 Check(b.Add(ru.Replace("\n","\r"))==0,"cr");
 Check(b.Add(ru+"\0")==-1,"null character");
 Check(b.Add(new string('c',24001))==-1,"oversized");
 Check(b.Add("https://pobb.in/")==-1,"url");Check(b.Add(null)==-1,"null");Check(b.Add("unrelated\n"+ru)==-1,"unrelated");Check(b.Add("Редкость: Обычный")==-1,"no separator");
 Check(b.Summary().Contains("+14 к максимуму здоровья") && b.Summary().EndsWith("Rating")&&b.Items.Count==2,"summary");
 Check(b.Add(ru.Replace("+14","+15"))==1,"same name");
 Check(b.Add("Редкость: Валюта\nСфера усиления\n--------\nРазмер стопки: 2/30")==1,"currency");
 foreach(string p in new[]{"PathOfExileSteam","PathOfExile","PathOfExile_x64","PathOfExileEGS","PathOfExile2","PathOfExile_x64Steam","PathOfExile2Steam"}) Check(PocketItems.IsGame(p),p);
 foreach(string p in new[]{"notepad","chrome","PoE2-Pocket","PathOfExileLauncher","PathOfBuilding","PathOfExile.exe.bak",""})Check(!PocketItems.IsGame(p),p);
 for(int i=1;i<=60;i++)b.Add(ru+"\n"+i);
 Check(b.Items.Count==64 && b.Summary().EndsWith("60"),"long batch");
 Console.WriteLine(n+" tests passed");
 }
}
