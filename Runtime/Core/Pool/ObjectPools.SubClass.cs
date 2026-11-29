using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace PBBox
{
    public static partial class ObjectPools
    {
        /// <summary>
        /// 为通用类型提供对象池。会自动创建默认对象池。
        /// </summary>
        public static class Generic
        {
            private static ObjectPool<T> CreatePool<T>() where T : class, new()
            {
                var pool = new ObjectPool<T>(() => new T());
                pool.SetAutoTrimExpried(true);
                return pool;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static T Rent<T>() where T : class, new()
            {
                return GetOrCreatePool(CreatePool<T>).Rent();
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static PooledObject Rent<T>(out T obj) where T : class, new()
            {
                return GetOrCreatePool(CreatePool<T>).Rent(out obj);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static bool Return<T>(T obj) where T : class, new() => ObjectPools.Return(obj);
        }

        /// <summary>
        /// 为 List、Dictionary 和 HashSet 等集合类型提供对象池。会自动创建默认对象池。
        /// </summary>
        public static class Collection
        {
            private static ObjectPool<T> CreatePool<T, TItem>() where T : class, ICollection<TItem>, new()
            {
                var pool = new ObjectPool<T>(() => new T(), onReturn: obj => obj.Clear());
                pool.SetAutoTrimExpried(true);
                return pool;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static T Rent<T, TItem>() where T : class, ICollection<TItem>, new()
            {
                return GetOrCreatePool(CreatePool<T, TItem>).Rent();
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static PooledObject Rent<T, TItem>(out T obj) where T : class, ICollection<TItem>, new()
            {
                return GetOrCreatePool(CreatePool<T, TItem>).Rent(out obj);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static List<T> RentList<T>()
            {
                return GetOrCreatePool(CreatePool<List<T>, T>).Rent();
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static PooledObject RentList<T>(out List<T> obj)
            {
                return GetOrCreatePool(CreatePool<List<T>, T>).Rent(out obj);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static Dictionary<TKey, TValue> RentDictionary<TKey, TValue>()
            {
                return GetOrCreatePool(CreatePool<Dictionary<TKey, TValue>, KeyValuePair<TKey, TValue>>).Rent();
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static PooledObject RentDictionary<TKey, TValue>(out Dictionary<TKey, TValue> obj)
            {
                return GetOrCreatePool(CreatePool<Dictionary<TKey, TValue>, KeyValuePair<TKey, TValue>>).Rent(out obj);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static HashSet<T> RentHashSet<T>()
            {
                return GetOrCreatePool(CreatePool<HashSet<T>, T>).Rent();
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static PooledObject RentHashSet<T>(out HashSet<T> obj)
            {
                return GetOrCreatePool(CreatePool<HashSet<T>, T>).Rent(out obj);
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static bool Return<T>(T obj) where T : class, IEnumerable, new() => ObjectPools.Return(obj);
        }
    }
}