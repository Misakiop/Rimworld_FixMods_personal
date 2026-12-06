using System;
using System.Reflection;
using RimWorld;
using Verse;

namespace RwFixes
{
    public class CompProperties_ReplimatBridge : CompProperties
    {
        public float feedstockPerBatch = 5f;
        public float nutritionPerBatch = 10f;
        public int batchIntervalTicks = 250;

        public CompProperties_ReplimatBridge()
        {
            compClass = typeof(CompReplimatBridge);
        }
    }

    public class CompReplimatBridge : ThingComp
    {
        private CompPowerTrader power;
        private ThingComp storage;
        private PropertyInfo amountProp;
        private PropertyInfo capProp;
        private MethodInfo tryConsume;
        private int ticks;
        private bool initFailed;
        private bool warnedNoReplimat;

        private CompProperties_ReplimatBridge Props
        {
            get { return (CompProperties_ReplimatBridge)props; }
        }

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            power = parent.GetComp<CompPowerTrader>();
            Init();
        }

        private void Init()
        {
            if (storage != null || initFailed)
            {
                return;
            }
            try
            {
                if (parent.AllComps != null)
                {
                    foreach (ThingComp c in parent.AllComps)
                    {
                        if (c != null && c.GetType().Name == "CompResourceStorage")
                        {
                            storage = c;
                            break;
                        }
                    }
                }
                if (storage != null)
                {
                    amountProp = storage.GetType().GetProperty("AmountStored");
                    capProp = storage.GetType().GetProperty("StorageCapacity");
                }
                Type util = null;
                Assembly[] asms = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < asms.Length; i++)
                {
                    util = asms[i].GetType("Replimat.ReplimatUtility", false);
                    if (util != null)
                    {
                        break;
                    }
                }
                if (util != null)
                {
                    MethodInfo[] methods = util.GetMethods(BindingFlags.Public | BindingFlags.Static);
                    for (int i = 0; i < methods.Length; i++)
                    {
                        if (methods[i].Name == "TryConsumeFeedstock" && methods[i].GetParameters().Length == 2)
                        {
                            tryConsume = methods[i];
                            break;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                initFailed = true;
                Log.Error("[RW_Fixes] Replimat bridge init failed: " + e);
            }
        }

        public override void CompTick()
        {
            if (initFailed)
            {
                return;
            }
            if (storage == null)
            {
                Init();
                return;
            }
            if (power == null)
            {
                power = parent.GetComp<CompPowerTrader>();
            }
            if (power == null || !power.PowerOn || power.PowerNet == null)
            {
                return;
            }
            if (tryConsume == null)
            {
                if (!warnedNoReplimat)
                {
                    warnedNoReplimat = true;
                    Log.Message("[RW_Fixes] Replimat bridge: ReplimatUtility.TryConsumeFeedstock not found (is Replimat enabled?)");
                }
                return;
            }
            ticks++;
            if (ticks < Props.batchIntervalTicks)
            {
                return;
            }
            ticks = 0;
            try
            {
                float have = (float)amountProp.GetValue(storage, null);
                float cap = (float)capProp.GetValue(storage, null);
                if (have + Props.nutritionPerBatch > cap)
                {
                    return;
                }
                object[] args = new object[] { power.PowerNet, Props.feedstockPerBatch };
                if ((bool)tryConsume.Invoke(null, args))
                {
                    amountProp.SetValue(storage, have + Props.nutritionPerBatch, null);
                }
            }
            catch (Exception e)
            {
                initFailed = true;
                Log.Error("[RW_Fixes] Replimat bridge tick failed: " + e);
            }
        }

        public override string CompInspectStringExtra()
        {
            if (initFailed)
            {
                return "Replimat 转换器：初始化失败（详见日志）";
            }
            if (storage == null)
            {
                return null;
            }
            float have = (float)amountProp.GetValue(storage, null);
            float cap = (float)capProp.GetValue(storage, null);
            return "营养储量：" + have.ToString("F0") + " / " + cap.ToString("F0")
                + "\n每 " + Props.batchIntervalTicks + " tick 消耗 " + Props.feedstockPerBatch.ToString("F0")
                + " 饲料 → " + Props.nutritionPerBatch.ToString("F0") + " 营养";
        }
    }
}
