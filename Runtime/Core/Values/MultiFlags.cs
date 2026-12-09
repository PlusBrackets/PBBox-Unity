/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/
using System;

namespace PBBox.Core.Values
{
    [System.Serializable]
    public struct MultiFlags<TFlag1, TFlag2, TFlag3> where TFlag1 : Enum where TFlag2 : Enum where TFlag3 : Enum
    {
        public TFlag1 F1;
        public TFlag2 F2;
        public TFlag3 F3;

        public MultiFlags(TFlag1 flag1, TFlag2 flag2, TFlag3 flag3)
        {
            F1 = flag1;
            F2 = flag2;
            F3 = flag3;
        }

        public bool HasFlag(TFlag1 flag)
        {
            return F1.HasFlag(flag);
        }

        public bool HasFlag(TFlag2 flag)
        {
            return F2.HasFlag(flag);
        }

        public bool HasFlag(TFlag3 flag)
        {
            return F3.HasFlag(flag);
        }

        public bool HasFlag(MultiFlags<TFlag1, TFlag2, TFlag3> flags)
        {
            return HasFlag(flags.F1) && HasFlag(flags.F2) && HasFlag(flags.F3);
        }
    }

    [System.Serializable]
    public struct MultiFlags<TFlag1, TFlag2> where TFlag1 : Enum where TFlag2 : Enum
    {
        private TFlag1 F1;
        private TFlag2 F2;

        public MultiFlags(TFlag1 flag1, TFlag2 flag2)
        {
            F1 = flag1;
            F2 = flag2;
        }

        public bool HasFlag(TFlag1 flag)
        {
            return F1.HasFlag(flag);
        }

        public bool HasFlag(TFlag2 flag)
        {
            return F2.HasFlag(flag);
        }

        public bool HasFlag(MultiFlags<TFlag1, TFlag2> flags)
        {
            return HasFlag(flags.F1) && HasFlag(flags.F2);
        }
    }

    //TODO 使用源生成器通过特性生成 MultiFlags 结构体

    //    public struct MultiFlags
    //    {
    //        private Flag1 flag1;
    //        private Flag2 flag2;
    //
    //        public Flag1 Flag1 => flag1;
    //        public Flag2 Flag2 => flag2;
    //
    //        public MultiFlags(Flag1 flag1, Flag2 flag2)
    //        {
    //            this.flag1 = flag1;
    //            this.flag2 = flag2;
    //        }
    //
    //        public bool HasFlag(Flag1 flag)
    //        {
    //            return (flag1 & flag) == flag;
    //        }
    //
    //        public bool HasFlag(Flag2 flag)
    //        {
    //            return (flag2 & flag) == flag;
    //        }
    //
    //        public bool HasFlag(MultiFlags flags)
    //        {
    //            return HasFlag(flags.Flag1) && HasFlag(flags.Flag2);
    //        }
    //
    //        public static MultiFlags operator &(MultiFlags a, MultiFlags b)
    //        {
    //            return new MultiFlags(a.Flag1 & b.Flag1, a.Flag2 & b.Flag2);
    //        }
    //        
    //        public static MultiFlags operator &(MultiFlags a, Flag1 b)
    //        {
    //            return new MultiFlags(a.Flag1 & b, a.Flag2);
    //        }
    //
    //        ......
    //    }

}