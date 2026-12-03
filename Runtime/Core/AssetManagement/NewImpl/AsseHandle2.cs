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
        private IAssetOperate<T> Operate
        {
            get
            {
                if (_op == null || _op.Version != _version)
                {
                    throw new InvalidOperationException(Log.DecoException("AssetOperate is null or version mismatch.", "AssetHandle", Log.PBBoxLoggerName));
                }
                return _op;
            }
        }
        public Task<T> Task => Operate.Task;
        public bool IsDone => Operate.IsDone;
        public bool IsLoading => Operate.IsLoading;
        public T Asset => Operate.Asset;
        public bool IsValid => _op != null && _op.Version == _version;

        public AssetHandle2(IAssetOperate<T> op)
        {
            _op = op;
            _version = op.Version;
            if (_op is IAssetRefCountOperate refCountOperate)
            {
                refCountOperate.IncreaseReference();
            }
        }

        public void Release() => Dispose();

        public void Dispose()
        {
            if (_op != null && _op.Version == _version)
            {
                if (_op is IAssetRefCountOperate refCountOperate)
                {
                    refCountOperate.DecreaseReference();
                }
            }
            _op = null;
        }
    }
}