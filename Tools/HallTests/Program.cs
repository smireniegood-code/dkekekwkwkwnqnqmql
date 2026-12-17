using System;
using System.Collections.Generic;
using static HallRules;

static void Require(bool condition,string message){
    if(!condition)throw new Exception(message);
}
static HashSet<(int x,int z)> Reachable(bool open){
    var queue=new Queue<(int x,int z)>();
    var visited=new HashSet<(int x,int z)>();
    queue.Enqueue((0,-33));
    while(queue.Count>0){
        var (x,z)=queue.Dequeue();
        if(!Clear(x*.1f,z*.1f,open)||!visited.Add((x,z)))continue;
        queue.Enqueue((x-1,z));queue.Enqueue((x+1,z));
        queue.Enqueue((x,z-1));queue.Enqueue((x,z+1));
    }
    return visited;
}
var before=Reachable(false);
var after=Reachable(true);
foreach(var position in new[]{(-36,-30),(-35,-21),(35,-21),(36,-30),(0,-62),(0,-21)})
    Require(before.Contains(position),"Unreachable landmark "+position);
Require(!before.Contains((0,-105))&&after.Contains((0,-105)),"Door does not gate the note");
foreach(var position in new[]{(-35,-10),(35,-10),(0,-10),(0,-117),(35,-46),(25,-56),(8,-80)})
    Require(!after.Contains(position),"Collision missing "+position);
int events=0,items=0,keys=0;
string Visit(int flag)=>Inspect(flag,ref events,ref items,ref keys);
foreach(int bit in new[]{Letter,Door,Clock,Music,Chest})Visit(bit);
Require((events|items|keys)==0,"Bypass");
foreach(int bit in new[]{Picture,Chest,Music,Clock,Door,Letter}){
    Require(Visit(bit).Length>0&&((events&bit)==bit),"Missing event "+bit);
    int prior=events;
    Visit(bit);Require(events==prior,"Repeat "+bit);
}
Require(events==63&&items==1&&keys==1,"Missing reward");
Console.WriteLine($"Hall tests passed. Reachable cells {before.Count} before and {after.Count} after opening door.");
