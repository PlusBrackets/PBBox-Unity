/*--------------------------------------------------------
// Copyright (c) 2016-2026 PlusBrackets
// SPDX-License-Identifier: MIT
 --------------------------------------------------------*/

using System;
using System.Threading.Tasks;

namespace PBBox.Core.AssetManagement
{
    public partial struct AssetHandle2<T> : IDisposable where T : class
    {
        private IAssetOperate<T> _op;
        private int _version;
        internal IAssetOperate<T> Operate
        {
            get
            {
                if (_op == null || _op.Version != _version)
                {
                    throw new InvalidOperationException("AssetOperate is null or version mismatch.");
                }
                return _op;
            }
        }

        public AssetKey Key => Operate.Key;
        public Task<T> Task => Operate.Task;
        public bool IsDone => Operate.IsDone;
        public bool IsLoading => Operate.IsLoading;
        public T Asset => Operate.Asset;
        /// <summary>
        /// 是否有效，未被释放、资源已加载或正在加载中、且未过期
        /// </summary>
        public bool IsValid => _op != null && _op.Version == _version;
        /// <summary>
        /// 是否有效且存在资源实例
        /// </summary>
        public bool IsAssetValid => IsValid && _op.Asset != null;

        public event Action<T> OnLoadCompleteOnce { add => Operate.OnLoadCompleteOnce += value; remove => Operate.OnLoadCompleteOnce -= value; }
        public event Action<object> OnLoadCompleteOnceObject { add => Operate.OnLoadCompleteOnceObject += value; remove => Operate.OnLoadCompleteOnceObject -= value; }

        public AssetHandle2(IAssetOperate<T> op)
        {
            _op = op;
            _version = op.Version;
            _op.IncrementReferenceCount();
        }

        public bool Release()
        {
            if (IsValid)
            {
                _op.DecrementReferenceCount();
                _op = null;
                return true;
            }
            _op = null;
            return false;
        }

        public void Dispose()
        {
            if (IsValid)
            {
                _op.DecrementReferenceCount();
            }
            _op = null;
        }
    }
}