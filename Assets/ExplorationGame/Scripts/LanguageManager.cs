using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class LanguageManager : MonoBehaviour
{
    public static TextAsset textAssetData;

    private static string[] data;
      
    public enum Languages {English, French }
    public static Languages currentLanguage;
    public static int currentLanguageId;

    public static string[] outputData;

    public static Action<Languages, int> setLanguageEvent;
  
    public static void Init()
    {
        textAssetData = Resources.Load<TextAsset>("LanguageBoard");
        
        //Debug.Log(textAssetData.text);
          
        //data = textAssetData.text.Split(new [] {";", "\n"}, StringSplitOptions.None);
        data = textAssetData.text.Split(new [] {";"}, StringSplitOptions.None);

        SetLanguage((Languages)Enum.Parse(typeof(Languages), PlayerPrefs.GetString("LanguagePref", "English"))); //English, French
    }
  
    public static void SetLanguage(Languages language)
    {
        currentLanguage = language;
            
        int languageId = 2;
          
        switch (language)
        {
            case Languages.French :
                languageId = 1;
                break;
            case Languages.English :
                languageId = 2;
                break;
        }

        currentLanguageId = languageId;

        var nbrOfWord = 157; // = Last ID + 1 on LanguageBoard
          
        outputData = new string[nbrOfWord];
          
        for (int i = 0; i < nbrOfWord; i++)
        {
            //Debug.Log(data[languageId + 3 * i + 3]); //1 = french 2 = english, 3 * i (3 = length of the board, add 3 to get to the value below), + 3 = start at the scnd column

            string s = data[languageId + 3 * i + 3];
            char[] chars = s.ToCharArray();
            
            if (chars.Length > 0 && chars[0] == '"' && chars[chars.Length - 1] == '"')
            {
                List<char> list = chars.ToList();
                list.RemoveAt(0);
                list.RemoveAt(list.Count - 1);
                
                s = new string(list.ToArray());
            }

            //Some characters can't be used they should be replaced
            if (s.Contains("..")) //Replace ".." with "..."
                s = s.Replace("..", "...");

            if (s.Contains("u^"))
                s = s.Replace("u^", "û");

            if (s.Contains("^")) //Replace "^" with "ê"
                s = s.Replace("^", "ê");
            
            if (s.Contains("a&")) //Replace "a&" with "à"
                s = s.Replace("a&", "à");
            
            if (s.Contains("a#")) //Replace "a#" with "â"
                s = s.Replace("a#", "â");
            
            if (s.Contains("i#")) //Replace "i#" with "î"
                s = s.Replace("i#", "î");
            
            if (s.Contains("o#")) //Replace "o#" with "ô"
                s = s.Replace("o#", "ô");

            if (s.Contains("&")) //Replace "&" with "é"
                s = s.Replace("&", "é");

            if (s.Contains("~"))
                s = s.Replace("~", "è");
            
            if (s.Contains("#"))
                s = s.Replace("#", "'");

            outputData[i] = s;
        }
          
        //PlayerPrefs.SetString("LanguagePref", language.ToString());
          
        setLanguageEvent?.Invoke(language, languageId);
    }
}
