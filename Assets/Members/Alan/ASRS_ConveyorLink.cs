using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// Keeps every part of an ASRS that needs the conveyor pointed at the same
// belt as Item_ASRS.conveyor, so the belt only has to be linked once (on the
// ASRS) instead of on each part by hand.
//
// Parts kept in step with the ASRS:
//   - ASRS_Gripper_Controller.ConveyorBelt   (children of the ASRS, or any in
//                                             the scene whose Rack is this ASRS)
//   - Item_RFID_Sensor_ASRS.ConveyorBeltReference (any in the scene whose rack
//                                             is this ASRS)
// While the belt is linked, an empty gripper.RfidSensor / sensor.gripper slot
// is also filled with its partner: the gripper drops tables at the sensor,
// and the sensor hands RETRIEVE tasks to the gripper.
//
// If the ASRS has no belt yet but one of its parts does, the ASRS adopts that
// belt first (that's how scenes set up before this script get linked).
//
// Item_RFID_Sensor_ASRS is a shared script, so it's only written through its
// public fields, never edited.
public static class ASRS_ConveyorLink
{
    private const string UndoName = "Link ASRS Conveyor";

    // Links every part to asrs.conveyor (adopting a part's belt when the ASRS
    // has none). inEditor: record Undo and prefab-instance overrides so the
    // links are saved with the scene.
    public static void Share(Item_ASRS asrs, bool inEditor)
    {
        if (asrs == null)
            return;

        List<ASRS_Gripper_Controller> grippers = FindGrippers(asrs);
        List<Item_RFID_Sensor_ASRS> sensors = FindSensors(asrs);

        Item_Conveyor_Belt belt = asrs.conveyor;
        if (belt == null)
        {
            belt = FirstBelt(grippers, sensors);
            if (belt == null)
                return;

            Record(asrs, inEditor);
            asrs.conveyor = belt;
            Saved(asrs, inEditor);
        }

        // Prefer a sensor that reads this belt as the gripper's drop point.
        Item_RFID_Sensor_ASRS dropSensor = null;
        foreach (Item_RFID_Sensor_ASRS s in sensors)
        {
            if (dropSensor == null || s.ConveyorBeltReference == belt)
                dropSensor = s;
        }

        foreach (ASRS_Gripper_Controller g in grippers)
        {
            bool needsBelt = g.ConveyorBelt != belt;
            bool needsSensor = g.RfidSensor == null && dropSensor != null;
            if (!needsBelt && !needsSensor)
                continue;

            Record(g, inEditor);
            if (needsBelt) g.ConveyorBelt = belt;
            if (needsSensor) g.RfidSensor = dropSensor;
            Saved(g, inEditor);
        }

        ASRS_Gripper_Controller firstGripper = grippers.Count > 0 ? grippers[0] : null;
        foreach (Item_RFID_Sensor_ASRS s in sensors)
        {
            bool needsBelt = s.ConveyorBeltReference != belt;
            bool needsGripper = s.gripper == null && firstGripper != null;
            if (!needsBelt && !needsGripper)
                continue;

            Record(s, inEditor);
            if (needsBelt) s.ConveyorBeltReference = belt;
            if (needsGripper) s.gripper = firstGripper;
            Saved(s, inEditor);
        }
    }

    // The ASRS was unlinked (its conveyor cleared): clear the parts that were
    // still pointing at the old belt, so nothing keeps using it on its own.
    public static void Unlink(Item_ASRS asrs, Item_Conveyor_Belt oldBelt, bool inEditor)
    {
        if (asrs == null || oldBelt == null)
            return;

        foreach (ASRS_Gripper_Controller g in FindGrippers(asrs))
        {
            if (g.ConveyorBelt != oldBelt)
                continue;
            Record(g, inEditor);
            g.ConveyorBelt = null;
            Saved(g, inEditor);
        }

        foreach (Item_RFID_Sensor_ASRS s in FindSensors(asrs))
        {
            if (s.ConveyorBeltReference != oldBelt)
                continue;
            Record(s, inEditor);
            s.ConveyorBeltReference = null;
            Saved(s, inEditor);
        }
    }

    private static List<ASRS_Gripper_Controller> FindGrippers(Item_ASRS asrs)
    {
        var found = new List<ASRS_Gripper_Controller>(asrs.GetComponentsInChildren<ASRS_Gripper_Controller>(true));
        foreach (ASRS_Gripper_Controller g in Object.FindObjectsByType<ASRS_Gripper_Controller>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (g.Rack == asrs && g.gameObject.scene == asrs.gameObject.scene && !found.Contains(g))
                found.Add(g);
        }
        return found;
    }

    private static List<Item_RFID_Sensor_ASRS> FindSensors(Item_ASRS asrs)
    {
        var found = new List<Item_RFID_Sensor_ASRS>();
        foreach (Item_RFID_Sensor_ASRS s in Object.FindObjectsByType<Item_RFID_Sensor_ASRS>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (s.rack == asrs && s.gameObject.scene == asrs.gameObject.scene)
                found.Add(s);
        }
        return found;
    }

    private static Item_Conveyor_Belt FirstBelt(List<ASRS_Gripper_Controller> grippers, List<Item_RFID_Sensor_ASRS> sensors)
    {
        foreach (ASRS_Gripper_Controller g in grippers)
            if (g.ConveyorBelt != null)
                return g.ConveyorBelt;

        foreach (Item_RFID_Sensor_ASRS s in sensors)
            if (s.ConveyorBeltReference != null)
                return s.ConveyorBeltReference;

        return null;
    }

    private static void Record(Object target, bool inEditor)
    {
#if UNITY_EDITOR
        if (inEditor)
            Undo.RecordObject(target, UndoName);
#endif
    }

    private static void Saved(Object target, bool inEditor)
    {
#if UNITY_EDITOR
        if (inEditor)
        {
            PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            EditorUtility.SetDirty(target);
        }
#endif
    }
}
