// Generated from VA04 Submit01. No game reads. Row keys include renderer, state, slot, maps and both presets.
namespace YD.Art.VL01 {
 internal static class SubmitRules {
    internal static int Lip(string[] row,int team) {
       if((team!=0 && team!=1)||row==null||row.Length!=11)return 0;
       if(row[1]!="ST" || row[2]!="fitted" || row[9+team]!=(team==0?"Sandglass_Field_16":"Sandglass_RA_16"))return 0;
       foreach(var col in row)if(string.IsNullOrEmpty(col)||col.IndexOf('\t')>=0)return 0;
       switch(string.Join("\t",row)){
          case "97\tST\tfitted\tpv_turret_mbt/Root/Yaw/turret_simple_pitch_001/sk_turret_simple_pitch/Root/Pitch/turret_mount_01/cannonlong_barrel_001/Tube_LOD0\t4\tSG04_Deep_shale_BaseColor\tSG04_Deep_shale_BaseColor\tSG04_Normal\tSG04_NeutralMask\tSandglass_Field_16\tSandglass_RA_16": // LOD 0
          case "99\tST\tfitted\tpv_turret_mbt/Root/Yaw/turret_simple_pitch_001/sk_turret_simple_pitch/Root/Pitch/turret_mount_01/cannonlong_barrel_001/Tube_LOD1\t4\tSG04_Deep_shale_BaseColor\tSG04_Deep_shale_BaseColor\tSG04_Normal\tSG04_NeutralMask\tSandglass_Field_16\tSandglass_RA_16": // LOD 1
          case "101\tST\tfitted\tpv_turret_mbt/Root/Yaw/turret_simple_pitch_001/sk_turret_simple_pitch/Root/Pitch/turret_mount_01/cannonlong_barrel_001/Tube_LOD2\t4\tSG04_Deep_shale_BaseColor\tSG04_Deep_shale_BaseColor\tSG04_Normal\tSG04_NeutralMask\tSandglass_Field_16\tSandglass_RA_16": // LOD 2
          case "103\tST\tfitted\tpv_turret_mbt/Root/Yaw/turret_simple_pitch_001/sk_turret_simple_pitch/Root/Pitch/turret_mount_01/cannonlong_barrel_001/Tube_LOD3\t3\tSG04_Deep_shale_BaseColor\tSG04_Deep_shale_BaseColor\tSG04_Normal\tSG04_NeutralMask\tSandglass_Field_16\tSandglass_RA_16": // LOD 3
             return team+1;
          default:return 0;
       }
    }
    internal static int Side(string entity,long owner,long source,bool legacyPaletteActive,bool fieldConfirmed,bool rogueConfirmed) {
       if(legacyPaletteActive||fieldConfirmed==rogueConfirmed||owner==0||source!=owner)return -1;
       if(entity!="player_vehicle.ydmoss_mbt" && entity!="player_vehicle.ydsandglassg07_mbt")return -1;
       return rogueConfirmed?1:0;
    }
 }
}
