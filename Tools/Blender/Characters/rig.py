import bpy, math
from mathutils import Vector, Matrix, Quaternion
P='mixamorig:'
def upd(): bpy.context.view_layer.update()
def aim(arm,bone,d):
    pb=arm.pose.bones[P+bone]; m=pb.matrix.copy(); q=(pb.tail-pb.head).rotation_difference(Vector(d)); h=m.translation.copy()
    pb.matrix=Matrix.Translation(h)@(q.to_matrix().to_4x4())@Matrix.Translation(-h)@m; upd()
def turn(arm,bone,axis,ang):
    pb=arm.pose.bones[P+bone]; m=pb.matrix.copy(); h=m.translation.copy()
    pb.matrix=Matrix.Translation(h)@Matrix.Rotation(ang,4,axis)@Matrix.Translation(-h)@m; upd()
def tpose(arm,meshes):
    """Bends the natural MakeHuman stance into a T-pose and makes that the rest pose (Unity's humanoid reference)."""
    foot={s:arm.data.bones[P+s+'Foot'].matrix_local.to_quaternion() for s in('Left','Right')}
    for s,x in(('Left',1),('Right',-1)):
        aim(arm,s+'UpLeg',(0,0,-1)); aim(arm,s+'Leg',(0,0,-1))
        pb=arm.pose.bones[P+s+'Foot']; pb.matrix=Matrix.Translation(pb.head)@foot[s].to_matrix().to_4x4(); upd()
        aim(arm,s+'Arm',(x,0,0)); aim(arm,s+'ForeArm',(x,0,0))
        def palm():
            b=arm.pose.bones; v=b[P+s+'HandPinky1'].head-b[P+s+'HandIndex1'].head; return math.atan2(v.z,v.y) # 0 = pinky straight back, palm down
        mid=arm.pose.bones[P+s+'HandMiddle1'].head-arm.pose.bones[P+s+'Hand'].head
        pb=arm.pose.bones[P+s+'Hand']; m=pb.matrix.copy(); h=m.translation.copy(); q=mid.rotation_difference(Vector((x,0,0)))
        pb.matrix=Matrix.Translation(h)@q.to_matrix().to_4x4()@Matrix.Translation(-h)@m; upd()
        a=palm(); turn(arm,s+'ForeArm','X',-a*0.6); turn(arm,s+'Hand','X',-palm())
    for o in meshes:
        bpy.context.view_layer.objects.active=o
        for md in list(o.modifiers):
            if md.type=='ARMATURE': bpy.ops.object.modifier_apply(modifier=md.name)
    bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); bpy.context.view_layer.objects.active=arm
    bpy.ops.object.mode_set(mode='POSE'); bpy.ops.pose.armature_apply(selected=False); bpy.ops.object.mode_set(mode='OBJECT')
    for o in meshes:
        md=o.modifiers.new('Armature','ARMATURE'); md.object=arm
