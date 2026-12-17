using System;
using System.IO;
using System.Security.Cryptography;

// Checksum detects accidental corruption. Never deserialize arbitrary types from the save file.
public sealed class SaveManager {
    readonly string file;
    bool preserveBackup;
    public SaveManager(string directory){file=Path.Combine(directory,"melody.sav");}

    static byte[] Verified(string path){
        if(!File.Exists(path)||new FileInfo(path).Length>65536)return null;
        byte[] all=File.ReadAllBytes(path);
        if(all.Length<=32)return null;
        int n=all.Length-32;
        using(var sha=SHA256.Create()){
            byte[] sum=sha.ComputeHash(all,0,n);
            for(int i=0;i<32;i++)if(all[n+i]!=sum[i])return null;
        }
        Array.Resize(ref all,n);
        return all;
    }

    public bool Load(Func<byte[],bool> decode){
        foreach(var path in new[]{file,file+".bak"}){
            try{
                var data=Verified(path);
                if(data!=null&&decode(data)){
                    preserveBackup=path!=file;
                    return true;
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}catch(FormatException){}
        }
        return false;
    }

    public bool Write(byte[] data){
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string temp=file+".tmp";
            using(var output=File.Create(temp))
            using(var sha=SHA256.Create()){
                output.Write(data,0,data.Length);
                output.Write(sha.ComputeHash(data),0,32);
                output.Flush(true);
            }
            if(File.Exists(file)) File.Replace(temp,file,preserveBackup?null:file+".bak");
            else File.Move(temp,file);
            preserveBackup=false;
            return true;
        }catch(IOException){return false;}
         catch(UnauthorizedAccessException){return false;}
         catch(NotSupportedException){return false;}
    }
}

public partial class Match {
    SaveManager saves;
    byte[] checkpoint;
    public bool CanResume => checkpoint!=null;

    byte[] Capture(){
        using(var stream=new MemoryStream())
        using(var w=new BinaryWriter(stream)){
            w.Write(randomState);
            foreach(int x in new[]{state,round,lives,mine,me,her,looks,swaps,chosen,other,spent,mark,
                remaining,ending,beat,previous,targetIndex,energy,awarded})w.Write(x);
            foreach(bool b in new[]{wheel,peek,secret,ate,mel,passed,hit,mogg})w.Write(b);
            foreach(int x in v)w.Write(x);
            foreach(int x in hand)w.Write(x);
            foreach(int x in lastLine)w.Write(x);
            foreach(bool b in known)w.Write(b);
            w.Write(t);w.Write(talk);w.Write(hint);
            return stream.ToArray();
        }
    }

    bool Restore(byte[] bytes){
        using(var r=new BinaryReader(new MemoryStream(bytes))){
            randomState=r.ReadUInt32();
            state=r.ReadInt32();round=r.ReadInt32();lives=r.ReadInt32();mine=r.ReadInt32();
            me=r.ReadInt32();her=r.ReadInt32();looks=r.ReadInt32();swaps=r.ReadInt32();
            chosen=r.ReadInt32();other=r.ReadInt32();spent=r.ReadInt32();mark=r.ReadInt32();
            remaining=r.ReadInt32();ending=r.ReadInt32();beat=r.ReadInt32();previous=r.ReadInt32();
            targetIndex=r.ReadInt32();energy=r.ReadInt32();awarded=r.ReadInt32();
            wheel=r.ReadBoolean();peek=r.ReadBoolean();secret=r.ReadBoolean();ate=r.ReadBoolean();
            mel=r.ReadBoolean();passed=r.ReadBoolean();hit=r.ReadBoolean();mogg=r.ReadBoolean();
            for(int i=0;i<3;i++)v[i]=r.ReadInt32();
            for(int i=0;i<3;i++)hand[i]=r.ReadInt32();
            for(int i=0;i<12;i++)lastLine[i]=r.ReadInt32();
            for(int i=0;i<3;i++)known[i]=r.ReadBoolean();
            t=r.ReadSingle();talk=r.ReadString();hint=r.ReadString();
            paused=false;
            return r.BaseStream.Position==bytes.Length && state>=FILL && state<=RESULT &&
                randomState!=0 && chosen>=0 && chosen<3 && other>=0 && other<3 &&
                targetIndex>=0 && targetIndex<3 && previous>=-1 && previous<15 &&
                Array.TrueForAll(hand,x=>x>=-1&&x<15) && energy>=0 && energy<=6 &&
                spent>=0 && spent<6 && mark>=0 && mark<6 && t>=0 && !float.IsInfinity(t);
        }
    }

    public bool Resume(){return CanResume&&Restore(checkpoint);}

    // v1 is a profile without settings or a run. The original prototype had no on-disk saves.
    bool Decode(byte[] data){
        using(var r=new BinaryReader(new MemoryStream(data))){
            int version=r.ReadInt32();
            if(version!=1&&version!=2)return false;
            var p=new ProgressProfile{
                chapter=r.ReadInt32(),coins=r.ReadInt32(),endings=r.ReadInt32(),achievements=r.ReadInt32(),
                keys=r.ReadInt32(),items=r.ReadInt32(),events=r.ReadInt32()
            };
            for(int i=0;i<p.levels.Length;i++)p.levels[i]=r.ReadInt32();
            byte[] run=null;
            if(version==2){
                p.mute=r.ReadBoolean();p.sway=r.ReadBoolean();p.quality=r.ReadInt32();
                int size=r.ReadInt32();
                if(size<0||size>8192)return false;
                if(size>0){
                    run=r.ReadBytes(size);
                    if(run.Length!=size||!new Match().Restore(run))return false;
                }
            }
            if(r.BaseStream.Position!=data.Length||p.quality<0||p.quality>2||p.chapter<1||p.chapter>3
                ||p.coins<0||Array.Exists(p.levels,x=>x<1||x>3))return false;
            profile=p;checkpoint=run;
            return true;
        }
    }

    public bool Load(string directory){
        saves=new SaveManager(directory);
        return saves.Load(Decode);
    }
    public bool Save(){
        if(state>=END)checkpoint=null;
        else if(state!=MENU && saves!=null)checkpoint=Capture();
        if(saves==null)return false;
        using(var stream=new MemoryStream())
        using(var w=new BinaryWriter(stream)){
            w.Write(2);
            foreach(int x in new[]{profile.chapter,profile.coins,profile.endings,profile.achievements,
                profile.keys,profile.items,profile.events})w.Write(x);
            foreach(int x in profile.levels)w.Write(x);
            w.Write(profile.mute);w.Write(profile.sway);w.Write(profile.quality);
            w.Write(checkpoint?.Length??0);
            if(checkpoint!=null)w.Write(checkpoint);
            return saves.Write(stream.ToArray());
        }
    }
}
