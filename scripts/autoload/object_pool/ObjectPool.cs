using System.Collections.Generic;
using Godot;

namespace Jousthog;

public partial class ObjectPool : Node
{
    public static ObjectPool Singleton { get; private set; } = null;

    private sealed class ObjectPoolInstance(PackedScene scene, Node parent)
    {
        public PackedScene Scene = scene;
        public Node Parent = parent;
        public Queue<Node> PooledObjects = [];
        public HashSet<Node> ActiveObjects = [];
    }

    private static readonly Dictionary<string, ObjectPoolInstance> _objectPools = [];

    #region Objects
    public static Node Spawn(string key)
    {
        if (!_objectPools.TryGetValue(key, out var objectPool))
        {
            GD.PushError($"Cannot spawn object from pool '{key}' because the pool has not been created.");
            return null;
        }

        Node node;
        if (objectPool.PooledObjects.Count > 0)
        {
            node = objectPool.PooledObjects.Dequeue();

            if (!IsInstanceValid(node))
            {
                GD.PushWarning($"Discarded a freed node from object pool '{key}'.");
                node = CreateObject(key, objectPool, enqueue: false);
            }
        }
        else
        {
            GD.PushWarning($"Object pool '{key}' has no pooled objects, growing pool size by 1.");
            node = CreateObject(key, objectPool, enqueue: false);
        }

        objectPool.ActiveObjects.Add(node);
        EnableObject(node);

        return node;
    }

    public static void Destroy(Node node)
    {
        string key = node.HasMeta("object_pool_key") ? node.GetMeta("object_pool_key").AsString() : "";
        if (string.IsNullOrWhiteSpace(key) || !_objectPools.TryGetValue(key, out var objectPool))
        {
            GD.PushWarning("Cannot return object to pool because the object's key was not recognized, freeing the node instead.");
            node.QueueFree();
            return;
        }

        if (!objectPool.ActiveObjects.Remove(node))
        {
            GD.PushWarning($"Node was already returned to object pool '{key}', destroy ignored.");
            return;
        }

        DisableObject(node);
        objectPool.PooledObjects.Enqueue(node);
    }

    public static void DestroyAll(string key)
    {
        if (!_objectPools.TryGetValue(key, out var objectPool))
        {
            GD.PushError($"Cannot return all objects to pool '{key}' because the pool has not been created.");
            return;
        }

        foreach (Node node in objectPool.ActiveObjects)
            Destroy(node);
    }
    #endregion

    #region Pools
    public static void Create(string key, PackedScene scene, int size, Node parent)
    {
        if (_objectPools.ContainsKey(key))
        {
            GD.PushError($"Object pool '{key}' has already been created.");
            return;
        }

        if (scene == null)
        {
            GD.PushError($"Cannot create object pool '{key}' because scene is null.");
            return;
        }

        if (!IsInstanceValid(parent))
        {
            GD.PushError($"Cannot create object pool '{key}' because parent is invalid.");
            return;
        }

        ObjectPoolInstance objectPool = new(scene, parent);
        _objectPools.Add(key, objectPool);

        for (int i = 0; i < size; i++)
            CreateObject(key, objectPool);
    }

    public static void Remove(string key)
    {
        if (!_objectPools.TryGetValue(key, out var objectPool))
        {
            GD.PushWarning($"Cannot remove object pool '{key}' because it has not been created.");
            return;
        }

        foreach (Node node in objectPool.PooledObjects)
            if (IsInstanceValid(node))
                node.QueueFree();
        
        foreach (Node node in objectPool.ActiveObjects)
            if (IsInstanceValid(node))
                node.QueueFree();
        
        _objectPools.Remove(key);
    }

    public static void RemoveAll()
    {
        foreach (string key in _objectPools.Keys)
            Remove(key);
    }
    #endregion
    
    #region Lifecycle
    public override void _EnterTree()
    {
        if (Singleton != null)
        {
            QueueFree();
            return;
        }

        Singleton = this;
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void _Ready()
    {
        if (Singleton != this)
            return;
        
    }

    public override void _ExitTree()
    {
        if (Singleton != this)
            return;
        
        RemoveAll();
        Singleton = null;
    }
    #endregion

    #region Internal
    private static void EnableObject(Node node) => ToggleObject(node, true);
    private static void DisableObject(Node node) => ToggleObject(node, false);
    private static void ToggleObject(Node node, bool? enabled = null)
    {
        bool isEnabled = enabled ?? !node.IsProcessing();

        node.SetProcess(isEnabled);
        node.SetProcessInput(isEnabled);
        node.SetProcessShortcutInput(isEnabled);
        node.SetProcessUnhandledInput(isEnabled);
        node.SetProcessUnhandledKeyInput(isEnabled);
        node.SetPhysicsProcess(isEnabled);

        if (node is Node2D node2d)
            node2d.Visible = isEnabled;
        
        if (node is Node3D node3d)
            node3d.Visible = isEnabled;
        
        if (node is Control control)
            control.Visible = isEnabled;
        
        if (node is IPooledObject pooledObject)
        {
            if (isEnabled)
                pooledObject.EnableObject();
            else
                pooledObject.DisableObject();
        }
    }

    private static Node CreateObject(string key, ObjectPoolInstance objectPool, bool enqueue = true)
    {
        Node node = objectPool.Scene.Instantiate();
        node.SetMeta("object_pool_key", key);

        if (objectPool.Parent.IsNodeReady())
        {
            objectPool.Parent.AddChild(node);
            DisableObject(node);
        }
        else
        {
            objectPool.Parent.CallDeferred(Node.MethodName.AddChild, node);
            Singleton.CallDeferred(MethodName.DisableObject, node);
        }

        if (enqueue)
            objectPool.PooledObjects.Enqueue(node);
        
        return node;
    }
    #endregion

}
