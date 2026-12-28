using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;

namespace CapyMergeDefense.Core
{
    // The lobby and combat use exactly the same Godot scene, camera and rigs.
    public sealed partial class PortraitMatch
    {
        private bool _alisiosBusy, _alisiosPaused;
        private string _alisiosId, _alisiosLog;
        private Process _alisiosDesktop;
        private bool _alisiosAudio;
        private RectTransform _alisiosCover;
        private Text _alisiosStatus;
        internal Action<bool> AlisiosPreview;

        private void CreateAlisiosLink()
        {
            var gallery=MakeButton("Galería de Alisios",_home,new Vector2(399,430),
                new Vector2(194,117),DeepTeal,()=>OpenAlisios(true),out var label);
            Glaze((Image)gallery.targetGraphic,Finish.Glass);
            label.text="GALERÍA\n3D";
            label.fontSize=label.resizeTextMaxSize=33;
            _alisiosCover=FullHubPage("Embarque de Alisios");
            Surface(Rect("Mar",_alisiosCover,Vector2.zero,new Vector2(2200,2800)),FlightInk).raycastTarget=true;
            var art=AddArt(Rect("Puerto",_alisiosCover,new Vector2(0,421),new Vector2(1080,1080)),FlightArt("Bazaar"),Color.white);
            art.uvRect=new Rect(0,.42f,1,.55f);
            Weather(_alisiosCover,FlightWeather.Sky.Launch);
            var card=HubCard("Embarque",_alisiosCover,new Vector2(0,-265),new Vector2(968,660),HubCoal,HubAccent);
            OutlinedTitle("Alisios",card,"ALISIOS",new Vector2(0,185),new Vector2(860,165),111,Cream);
            _alisiosStatus=Label("Estado de embarque",card,"",new Vector2(0,-14),new Vector2(849,212),37,FlightSun,true);
            MakeButton("Regresar al refugio",card,new Vector2(0,-220),new Vector2(625,112),DeepTeal,()=>{
                if(!_alisiosBusy) _alisiosCover.gameObject.SetActive(false);
            },out var back);
            back.text="Volver a cubierta";
            _alisiosCover.gameObject.SetActive(false);
        }

        private void OpenAlisios(bool gallery)
        {
            if(_playing || _alisiosBusy) return;
            if(AlisiosPreview!=null) { AlisiosPreview(gallery); return; }
            _alisiosId=Guid.NewGuid().ToString("N");
            _alisiosLog=Path.Combine(Application.persistentDataPath,"alisios-"+_alisiosId+".jsonl");
            _alisiosAudio=AudioListener.pause;
            _alisiosBusy=true;
            if(_deckModel!=null) _deckModel.enabled=false;
            _alisiosPaused=false;
            _alisiosStatus.text="Preparando la isla y la tripulación…";
            _alisiosCover.gameObject.SetActive(true);
            _alisiosCover.SetAsLastSibling();
            StartCoroutine(LaunchIsland(gallery));
        }

        private IEnumerator LaunchIsland(bool gallery)
        {
            yield return null;
#if UNITY_ANDROID && !UNITY_EDITOR
            string pack=Path.Combine(Application.temporaryCachePath,"alisios-"+Application.buildGUID+".zip");
            if(!File.Exists(pack))
            {
                string staging=pack+".part";
                using(var request=new UnityWebRequest(Application.streamingAssetsPath+"/Alisios.zip","GET"))
                {
                    request.downloadHandler=new DownloadHandlerFile(staging){removeFileOnAbort=true};
                    yield return request.SendWebRequest();
                    if(request.result!=UnityWebRequest.Result.Success)
                    {
                        IslandError(request.error);
                        yield break;
                    }
                }
                try
                {
                    File.Move(staging,pack);
                    foreach(var old in Directory.GetFiles(Application.temporaryCachePath,"alisios-*.zip"))
                        if(old!=pack) File.Delete(old);
                }
                catch(Exception ex) { IslandError(ex.Message); yield break; }
            }
            try
            {
                using var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var host=player.GetStatic<AndroidJavaObject>("currentActivity");
                using var bridge=new AndroidJavaClass("com.novvin.capybattle.CapyAlisiosActivity");
                AudioListener.pause=true;
                bridge.CallStatic("launch",host,pack,_alisiosId,_alisiosLog,gallery);
            }
            catch(Exception ex) { IslandError(ex.Message); yield break; }
            float deadline=Time.realtimeSinceStartup+18f;
            while(!_alisiosPaused && Time.realtimeSinceStartup<deadline) yield return null;
            if(!_alisiosPaused) { IslandError("Android no confirmó la apertura de la isla."); yield break; }
            while(_paused || !Application.isFocused) yield return null;
#else
            try
            {
#if UNITY_EDITOR
                string exe=Environment.GetEnvironmentVariable("CAPY_GODOT");
                if(string.IsNullOrWhiteSpace(exe)) exe="godot";
                string root=Path.GetFullPath(Path.Combine(Application.dataPath,"../../godot_alisios"));
                string options="--path "+Arg(root);
#else
                string exe=Path.Combine(Application.streamingAssetsPath,"Alisios.exe");
                string options="--main-pack "+Arg(Path.Combine(Application.streamingAssetsPath,"Alisios.zip"));
#endif
                var info=new ProcessStartInfo {
                    FileName=exe, UseShellExecute=false,
                    Arguments=options+" -- --sesion="+_alisiosId+" "+Arg("--salida="+_alisiosLog)+(gallery?" --armas":"")
                };
                _alisiosDesktop=Process.Start(info);
                if(_alisiosDesktop==null) throw new IOException("No se pudo abrir el motor.");
                AudioListener.pause=true;
                _alisiosStatus.text="Partida abierta. Vuelve desde el puerto de Alisios.";
            }
            catch(Exception ex) { IslandError(ex.Message); yield break; }
            while(!_alisiosDesktop.HasExited) yield return null;
            int code=_alisiosDesktop.ExitCode;
            _alisiosDesktop.Dispose(); _alisiosDesktop=null;
            if(code!=0) { IslandError("El motor se cerró con código "+code); yield break; }
#endif
            AudioListener.pause=_alisiosAudio;
            _alisiosBusy=false;
            _alisiosCover.gameObject.SetActive(false);
            try
            {
                var path=_alisiosLog+".hero";
                if(File.Exists(path) && new FileInfo(path).Length<8 &&
                   int.TryParse(File.ReadAllText(path),out int hero) && hero>=0 && hero<AlisiosDeck.Heroes.Length)
                {
                    PlayerPrefs.SetInt(CrewPreference,hero);
                    PlayerPrefs.Save();
                    File.Delete(path);
                }
            }
            catch(IOException ex) { Debug.LogWarning(ex.Message); }
            ShowHome();
            try { ImportIslandResults(); }
            catch(Exception ex) { Debug.LogWarning("Alisios — "+ex.Message); }
            RefreshHud();
        }

        private static string Arg(string value) => "\""+value.Replace("\"","")+"\"";
        private void IslandError(string message)
        {
            _alisiosBusy=false;
            AudioListener.pause=_alisiosAudio;
            if(_deckModel!=null) _deckModel.enabled=_hubPage==HubPage.Home;
            _alisiosStatus.text="No se pudo abrir Alisios. Comprueba la instalación de Godot 4.8 y el paquete de la isla.";
            Debug.LogError("Alisios — "+message);
        }

        [Serializable]
        internal sealed class IslandScore
        {
            public string id;
            public long ronda;
            public int total, puesto, segundos, bajas;

            public bool Valid(string session) => !string.IsNullOrEmpty(session) && id==session && ronda>0 &&
                (total==50 || total==60 || total==7) && puesto>=1 && puesto<=total &&
                segundos>=0 && segundos<=3600 && bajas>=0 && bajas<total;
        }

        private void ImportIslandResults()
        {
            if(!File.Exists(_alisiosLog) || new FileInfo(_alisiosLog).Length>65536) return;
            var stats=_profile.journey;
            var seen=new HashSet<long>();
            int day=UtcDay(), gold=0;
            foreach(string line in File.ReadLines(_alisiosLog))
            {
                if(line.Length>512 || string.IsNullOrWhiteSpace(line)) continue;
                IslandScore score;
                try { score=JsonUtility.FromJson<IslandScore>(line); }
                catch(ArgumentException) { continue; }
                if(score==null || !score.Valid(_alisiosId) || !seen.Add(score.ronda)) continue;
                stats.cupGames++;
                if(score.puesto==1) stats.cupWins++;
                if(stats.cupRecord==0 || stats.cupRecord>score.puesto) stats.cupRecord=score.puesto;
                if(day>stats.cupRewardDay) { stats.cupRewardDay=day; stats.cupRewards=0; }
                if(day!=stats.cupRewardDay || stats.cupRewards>=4 || (score.segundos<25 && score.bajas==0)) continue;
                // Keep the previous 16-place payout scale, even for a 60-character match.
                int rank=Mathf.RoundToInt(15f*(score.total-score.puesto)/(score.total-1));
                gold+=20+rank*3+Mathf.Min(25,score.bajas*5);
                stats.experience+=5+rank;
                stats.cupRewards++;
            }
            if(gold>0) _economy.AddPermanentGold(gold);
            if(seen.Count>0) { SaveProfile(); ShowHomeNotice("Alisios   ·   "+seen.Count+" partidas   ·   +"+gold+" oro"); }
            File.Delete(_alisiosLog);
        }
    }
}
