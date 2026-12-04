using System;
using System.Collections.Generic;
using FruitFactory.Core.Logging;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FruitFactory.Core.Pooling
{
    /// <summary>
    /// Пул экземпляров префаба: единственное место, где во время игры создаются объекты.
    /// Прогревается до старта (Prewarm), выданные объекты активны, возвращённые — выключены
    /// и лежат под root.
    /// </summary>
    public sealed class PrefabPool<T> where T : Component
    {
        private readonly T _prefab;
        private readonly Transform _root;
        private readonly Stack<T> _free;
        private readonly HashSet<T> _freeSet;

        public PrefabPool(T prefab, Transform root, int prewarm = 0)
        {
            if (prefab == null)
                throw new ArgumentNullException(nameof(prefab), $"PrefabPool<{typeof(T).Name}>: префаб не задан.");

            _prefab = prefab;
            _root = root;
            _free = new Stack<T>(Mathf.Max(prewarm, 4));
            _freeSet = new HashSet<T>();
            Prewarm(prewarm);
        }

        public int CountActive { get; private set; }

        public int CountInactive => _free.Count;

        public void Prewarm(int count)
        {
            for (var i = _free.Count; i < count; i++)
                Push(Create());
        }

        public T Get()
        {
            T item;
            if (_free.Count > 0)
            {
                item = _free.Pop();
                _freeSet.Remove(item);
            }
            else
            {
                item = Create();
                GameLog.Warning(nameof(PrefabPool<T>), $"{_prefab.name}: пул пуст, создан новый экземпляр. Увеличьте прогрев.");
            }

            item.gameObject.SetActive(true);
            CountActive++;
            return item;
        }

        public void Release(T item)
        {
            if (item == null)
                return;

            if (_freeSet.Contains(item))
            {
                GameLog.Warning(nameof(PrefabPool<T>), $"{_prefab.name}: объект уже возвращён в пул.");
                return;
            }

            Push(item);
            CountActive--;
        }

        private T Create()
        {
            var item = Object.Instantiate(_prefab, _root);
            item.gameObject.SetActive(false);
            return item;
        }

        private void Push(T item)
        {
            item.gameObject.SetActive(false);
            if (item.transform.parent != _root)
                item.transform.SetParent(_root, false);
            _free.Push(item);
            _freeSet.Add(item);
        }
    }
}
