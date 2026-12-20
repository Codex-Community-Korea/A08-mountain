using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class MergedDungeon
{
    [Header("두더지 유해")]
    [Range(0,1)] public float remainsChance=.18f;
    [Min(0)] public int maxRemains=2;
    int remainsCount;
    Transform remains,skull;
    SpriteRenderer bag,medicine;
    bool searched,broken;
    Vector2 headVelocity;

    public void SelectEquipment(Keyboard k,Gamepad pad)
    {
        int index=k?.digit1Key.wasPressedThisFrame==true?0:
            k?.digit2Key.wasPressedThisFrame==true?1:
            k?.digit3Key.wasPressedThisFrame==true?2:
            k?.digit4Key.wasPressedThisFrame==true?3:-1;
        if(index>=0 && !Run.SelectSlot(index))Hint("빈 슬롯");
        if(pad?.leftShoulder.wasPressedThisFrame==true && !Run.SelectPotion())Hint("회복약 없음");
        if(k?.qKey.wasPressedThisFrame==true || pad?.buttonNorth.wasPressedThisFrame==true)Run.NextWeapon();
    }
    public void DrinkPotion()=>Hint(Run.DrinkPotion()?"체력 회복":"체력이 가득 찼습니다");

    bool CanSearch=>remains && remains.gameObject.activeSelf && !searched &&
        !loot.Nearby && reading==null && Vector2.Distance(Pos,remains.position)<2.1f;

    bool TrySearch()
    {
        if(!CanSearch)return false;
        searched=true;
        return true;
    }

    // Search close to the actual landing, including narrow ledges. Reject paths across voids.
    bool ClearGround(Vector2 p,float radius)
    {
        if(!Ground(p))return false;
        for(int i=0;i<8;i++)
        {
            float a=i*Mathf.PI/4;
            if(!Ground(p+radius*new Vector2(Mathf.Cos(a),Mathf.Sin(a))))return false;
        }
        foreach(Transform post in arena.pillars)
            if(post.gameObject.activeInHierarchy && Vector2.Distance(p,post.position)<radius+.65f)return false;
        return true;
    }

    bool ValidSpot(Vector2 p)
    {
        if(!ClearGround(p,1.15f))return false;
        foreach(var station in loot.Stations)
            if(station && station.gameObject.activeInHierarchy && Vector2.Distance(p,station.transform.position)<4)return false;
        foreach(var guide in guides)
            if(guide.art && guide.layer==floor && Vector2.Distance(p,guide.art.transform.position)<4)return false;
        for(int i=1;i<12;i++)if(!Ground(Vector2.Lerp(Pos,p,i/12f)))return false;
        return true;
    }

    ArenaStation batteryChest;
    void PlaceBatteryChest()
    {
        if(batteryChest)batteryChest.gameObject.SetActive(false);
        if(training || floor<4 || floor>=Goal || Run.HasThunder)return;
        // Offer the chest on the first reachable landing, even after skipping floors.
        for(int i=0;i<96;i++)
        {
            float a=i*2.399963f;
            Vector2 p=Pos+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*Mathf.Lerp(6,2.6f,i/95f);
            if(!ValidSpot(p))continue;
            if(!batteryChest)batteryChest=loot.CreateChest();
            batteryChest.transform.position=p;
            batteryChest.gameObject.SetActive(true);
            break;
        }
    }

    void PlaceRemains()
    {
        if(remains)remains.gameObject.SetActive(false);
        if(training || floor<=0 || floor>=Goal || remainsCount>=maxRemains ||
           Random.value>=remainsChance)return;
        float start=Random.value*2*Mathf.PI;
        for(int i=0;i<96;i++)
        {
            float a=start+i*2.399963f;
            Vector2 p=Pos+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*Mathf.Lerp(7,2.5f,i/95f);
            if(!ValidSpot(p))continue;
            if(!remains)BuildRemains();
            remains.position=p;
            remains.gameObject.SetActive(true);
            remainsCount++;
            searched=broken=false;
            headVelocity=Vector2.zero;
            skull.localPosition=Vector3.zero;
            skull.localRotation=Quaternion.identity;
            bag.color=Color.white;
            bag.transform.localScale=Vector3.one*(.66f/Mathf.Max(bag.sprite.bounds.size.x,bag.sprite.bounds.size.y));
            medicine.gameObject.SetActive(true);
            return;
        }
    }

    void BuildRemains()
    {
        Transform Child(string title,Transform parent)
        {
            var part=new GameObject(title).transform;
            part.SetParent(parent,false);
            return part;
        }
        remains=Child("Fallen mole",transform);
        var pose=Child("Pose",remains);
        pose.localRotation=Quaternion.Euler(0,0,90);
        skull=Child("Detached head pivot",pose);
        // Reuse only the resting pixel meshes, never the player controller or its colliders.
        foreach(string part in new[]{"Body","Head"})
        {
            var source=arena.moleArt.Find(part);
            var copy=Child(part,part=="Head"?skull:pose);
            copy.localPosition=source.localPosition;
            copy.localScale=source.localScale;
            copy.gameObject.AddComponent<MeshFilter>().sharedMesh=source.GetComponent<MeshFilter>().sharedMesh;
            var renderer=copy.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=source.GetComponent<MeshRenderer>().sharedMaterial;
            renderer.sortingOrder=part=="Head"?-2:-3;
            var props=new MaterialPropertyBlock();
            props.SetColor("_Color",new Color(.65f,.57f,.53f));
            renderer.SetPropertyBlock(props);
        }
        bag=Child("Satchel",remains).gameObject.AddComponent<SpriteRenderer>();
        bag.transform.localPosition=new Vector3(.63f,-.44f,0);
        DungeonArt.Fit(bag,"Backpack",.66f);
        bag.sortingOrder=-1;
        medicine=Child("Medicine",remains).gameObject.AddComponent<SpriteRenderer>();
        medicine.transform.localPosition=new Vector3(.65f,-.1f,0);
        DungeonArt.Fit(medicine,"HeartFull",.3f);
        medicine.sortingOrder=0;
    }

    public void StrikeRemains(Vector2 origin,Vector2 axis,float from,float to,float reach)
    {
        if(!remains || !remains.gameObject.activeSelf || broken)return;
        Vector2 d=(Vector2)remains.position-origin;
        float angle=Vector2.SignedAngle(axis,d);
        if(d.magnitude>reach+.5f || angle<from || angle>to)return;
        broken=true;
        headVelocity=(d.sqrMagnitude>.001f?d.normalized:axis)*8;
        arena.sounds.Action("BoneBreak",remains.position,1.25f);
    }

    void UpdateRemains()
    {
        if(!broken || !remains || !remains.gameObject.activeSelf || headVelocity.sqrMagnitude<.01f)return;
        float dt=Time.deltaTime;
        Vector2 next=(Vector2)skull.position+headVelocity*dt;
        if(ClearGround(next,.55f))skull.position=next;
        else headVelocity*=-.55f;
        skull.Rotate(0,0,headVelocity.magnitude*dt*110);
        headVelocity=Vector2.MoveTowards(headVelocity,Vector2.zero,13*dt);
    }
}
