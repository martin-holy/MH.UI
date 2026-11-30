using MH.UI.Controls;
using MH.UI.Dialogs;
using MH.Utils;
using MH.Utils.BaseClasses;
using MH.Utils.DB.Repositories;
using MH.Utils.Interfaces;
using MH.Utils.Localization;
using MH.Utils.Tree;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

namespace MH.UI.Tree;

public interface ITreeCategory : ITreeItem {
  public int Id { get; }
  public bool CanCopyItem { get; set; }
  public bool CanMoveItem { get; set; }

  public Task ItemCreate(ITreeItem parent);
  public Task ItemRename(ITreeItem item);
  public Task ItemDelete(ITreeItem item);
  public Task ItemMoveToGroup(ITreeItem item);

  public Task GroupCreate(ITreeItem parent);
  public Task GroupRename(ITreeGroup group);
  public Task GroupDelete(ITreeGroup group);
  public void GroupMove(ITreeGroup group, ITreeGroup dest, bool aboveDest);
  public Task GroupMoveInItems(ITreeGroup group);
  public IEnumerable<ITreeItem> GroupGetItemsToMove(ITreeGroup group);
  public bool GroupAnyItemsToMove(ITreeGroup group);

  public bool CanDrop(object? src, ITreeItem? dest);
  public Task OnDrop(object src, ITreeItem dest, bool aboveDest, bool copy);
}

public class TreeCategory : TreeItem, ITreeCategory {
  internal static class _loc {
    private static readonly Assembly _assembly = typeof(_loc).Assembly;

    private const string _prefix = "TreeCategory.";
    public const string DeleteMessage = _prefix + "Delete.dlg.Message";
    public const string DeleteTitle = _prefix + "Delete.dlg.Title";
    public const string GroupCreate = _prefix + "GroupCreate.cmd";
    public const string GroupCreateMessage = _prefix + "GroupCreate.dlg.Message";
    public const string GroupCreateTitle = _prefix + "GroupCreate.dlg.Title";
    public const string GroupDelete = _prefix + "GroupDelete.cmd";
    public const string GroupMoveInItems = _prefix + "GroupMoveInItems.cmd";
    public const string GroupMoveInItemsMessage = _prefix + "GroupMoveInItems.dlg.Message";
    public const string GroupMoveInItemsTitle = _prefix + "GroupMoveInItems.dlg.Title";
    public const string GroupRename = _prefix + "GroupRename.cmd";
    public const string GroupRenameMessage = _prefix + "GroupRename.dlg.Message";
    public const string GroupRenameTitle = _prefix + "GroupRename.dlg.Title";
    public const string ItemCreate = _prefix + "ItemCreate.cmd";
    public const string ItemCreateMessage = _prefix + "ItemCreate.dlg.Message";
    public const string ItemCreateTitle = _prefix + "ItemCreate.dlg.Title";
    public const string ItemDelete = _prefix + "ItemDelete.cmd";
    public const string ItemMoveToGroup = _prefix + "ItemMoveToGroup.cmd";
    public const string ItemRename = _prefix + "ItemRrename.cmd";
    public const string ItemRenameMessage = _prefix + "ItemRename.dlg.Message";
    public const string ItemRenameTitle = _prefix + "ItemRename.dlg.Title";

    static _loc() {
      LocalizationManager.Register(_assembly, [
        (DeleteMessage, "Do you really want to delete '{0}'?"),
        (DeleteTitle, "Delete Confirmation"),
        (GroupCreate, "New Group"),
        (GroupCreateMessage, "Enter the name of the new Group"),
        (GroupCreateTitle, "New Group"),
        (GroupDelete, "Delete Group"),
        (GroupMoveInItems, "Move items here"),
        (GroupMoveInItemsMessage + ".one", "Do you really want to move {0} item to this group?"),
        (GroupMoveInItemsMessage + ".other", "Do you really want to move {0} items to this group?"),
        (GroupMoveInItemsTitle, "Move items to group '{0}'"),
        (GroupRename, "Rename Group"),
        (GroupRenameMessage, "Enter the new name for the Group"),
        (GroupRenameTitle, "Rename Group"),
        (ItemCreate, "New"),
        (ItemCreateMessage, "Enter the name of the new Item"),
        (ItemCreateTitle, "New Item"),
        (ItemDelete, "Delete"),
        (ItemMoveToGroup, "Move to group"),
        (ItemRename, "Rename"),
        (ItemRenameMessage, "Enter the new name for the Item"),
        (ItemRenameTitle, "Rename Item")
      ]);
    }

    public static void Register() { }

    public static string Get(string key) =>
      LocalizationManager.Get(_assembly, key);

    public static string Format(string key, params object?[] args) =>
      LocalizationManager.Format(_assembly, key, args);

    public static string FormatPlural(string key, int count, params object?[] args) =>
      LocalizationManager.FormatPlural(_assembly, key, count, args);
  }

  private static void _localizeStatic() {
    ItemCreateCommand.Text = _loc.Get(_loc.ItemCreate);
    ItemRenameCommand.Text = _loc.Get(_loc.ItemRename);
    ItemDeleteCommand.Text = _loc.Get(_loc.ItemDelete);
    ItemMoveToGroupCommand.Text = _loc.Get(_loc.ItemMoveToGroup);
    GroupMoveInItemsCommand.Text = _loc.Get(_loc.GroupMoveInItems);
    GroupCreateCommand.Text = _loc.Get(_loc.GroupCreate);
    GroupRenameCommand.Text = _loc.Get(_loc.GroupRename);
    GroupDeleteCommand.Text = _loc.Get(_loc.GroupDelete);
  }

  public int Id { get; }
  public bool CanCopyItem { get; set; }
  public bool CanMoveItem { get; set; }
  public bool UseTreeDelete { get; set; }
  public TreeView TreeView { get; }

  public static AsyncRelayCommand<ITreeItem> ItemCreateCommand { get; } = new(
    (item, _) => _getCategory(item)?.ItemCreate(item!) ?? Task.CompletedTask, null, _loc.Get(_loc.ItemCreate));

  public static AsyncRelayCommand<ITreeItem> ItemRenameCommand { get; } = new(
    (item, _) => _getCategory(item)?.ItemRename(item!) ?? Task.CompletedTask, null, _loc.Get(_loc.ItemRename));

  public static AsyncRelayCommand<ITreeItem> ItemDeleteCommand { get; } = new(
    (item, _) => _getCategory(item)?.ItemDelete(item!) ?? Task.CompletedTask, null, _loc.Get(_loc.ItemDelete));

  public static AsyncRelayCommand<ITreeItem> ItemMoveToGroupCommand { get; } = new(
    (item, _) => _getCategory(item)?.ItemMoveToGroup(item!) ?? Task.CompletedTask, null, _loc.Get(_loc.ItemMoveToGroup));

  public static AsyncRelayCommand<ITreeGroup> GroupMoveInItemsCommand { get; } = new(
    (item, _) => _getCategory(item)?.GroupMoveInItems(item!) ?? Task.CompletedTask,
    item => _getCategory(item)?.GroupAnyItemsToMove(item!) ?? false, null, _loc.Get(_loc.GroupMoveInItems));

  public static AsyncRelayCommand<ITreeCategory> GroupCreateCommand { get; } = new(
    (item, _) => _getCategory(item)?.GroupCreate(item!) ?? Task.CompletedTask, null, _loc.Get(_loc.GroupCreate));

  public static AsyncRelayCommand<ITreeGroup> GroupRenameCommand { get; } = new(
    (item, _) => _getCategory(item)?.GroupRename(item!) ?? Task.CompletedTask, null, _loc.Get(_loc.GroupRename));

  public static AsyncRelayCommand<ITreeGroup> GroupDeleteCommand { get; } = new(
    (item, _) => _getCategory(item)?.GroupDelete(item!) ?? Task.CompletedTask, null, _loc.Get(_loc.GroupDelete));

  static TreeCategory() {
    LocalizationManager.LanguageChanged += _localizeStatic;
  }

  public TreeCategory(TreeView treeView, string icon, string name, int id) : base(icon, name) {
    Id = id;
    TreeView = treeView;
    TreeView.RootHolder.Add(this);
    TreeView.ItemSelectedEvent += (_, item) => _onItemSelected(item);
  }

  public virtual Task ItemCreate(ITreeItem parent) => throw new NotImplementedException();
  public virtual Task ItemRename(ITreeItem item) => throw new NotImplementedException();
  public virtual Task ItemDelete(ITreeItem item) => throw new NotImplementedException();
  public virtual Task ItemMoveToGroup(ITreeItem item) => throw new NotImplementedException();
  public virtual Task GroupCreate(ITreeItem parent) => throw new NotImplementedException();
  public virtual Task GroupRename(ITreeGroup group) => throw new NotImplementedException();
  public virtual Task GroupDelete(ITreeGroup group) => throw new NotImplementedException();
  public virtual void GroupMove(ITreeGroup group, ITreeGroup dest, bool aboveDest) => throw new NotImplementedException();
  public virtual Task GroupMoveInItems(ITreeGroup group) => throw new NotImplementedException();
  public virtual IEnumerable<ITreeItem> GroupGetItemsToMove(ITreeGroup group) => [];
  public virtual bool GroupAnyItemsToMove(ITreeGroup group) => false;

  protected virtual void _onItemSelected(object item) { }

  public virtual bool CanDrop(object? src, ITreeItem? dest) =>
    _canDrop(src as ITreeItem, dest);

  public virtual Task OnDrop(object src, ITreeItem dest, bool aboveDest, bool copy) =>
    throw new NotImplementedException();

  private static bool _canDrop(ITreeItem? src, ITreeItem? dest) {
    if (src == null || dest == null || ReferenceEquals(src, dest) ||
        ReferenceEquals(src.Parent, dest) || ReferenceEquals(dest.Parent, src) ||
        src is ITreeGroup && dest is not ITreeGroup) return false;

    // if src or dest categories are null, or they are not equal
    if (src.GetParentOf<ITreeCategory>() is not { } srcCat ||
        dest.GetParentOf<ITreeCategory>() is not { } destCat ||
        !ReferenceEquals(srcCat, destCat)) return false;

    return true;
  }

  public static async Task<string?> GetNewName(bool forItem, string? oldName, ITreeItem item, Func<ITreeItem, string?, string?> validator, string icon) {
    var title = string.Empty;
    var message = string.Empty;

    if (forItem) {
      if (string.IsNullOrEmpty(oldName)) {
        title = _loc.Get(_loc.ItemCreateTitle);
        message = _loc.Get(_loc.ItemCreateMessage);
      }
      else {
        title = _loc.Get(_loc.ItemRenameTitle);
        message = _loc.Get(_loc.ItemRenameMessage);
      }
    }
    else {
      if (string.IsNullOrEmpty(oldName)) {
        title = _loc.Get(_loc.GroupCreateTitle);
        message = _loc.Get(_loc.GroupCreateMessage);
      }
      else {
        title = _loc.Get(_loc.GroupRenameTitle);
        message = _loc.Get(_loc.GroupRenameMessage);
      }
    }

    var inputDialog = new InputDialog(title, message, icon, oldName, answer => validator(item, answer));
    var result = await Dialog.ShowAsync(inputDialog);

    return result == 1 && !string.IsNullOrEmpty(inputDialog.Answer)
      ? inputDialog.Answer
      : string.Empty;
  }

  private static ITreeCategory? _getCategory(ITreeItem? item) =>
    item.GetParentOf<ITreeCategory>();
}

public class TreeCategory<TI>(TreeView treeView, string icon, string name, int id, ITreeRepository<TI> treeRepository)
  : TreeCategory(treeView, icon, name, id) where TI : class, ITreeItem {

  public bool ScrollToAfterCreate { get; set; }
  protected ITreeRepository<TI> _treeRepository = treeRepository;

  public event EventHandler<TreeItemDroppedEventArgs>? AfterDropEvent;

  public override async Task ItemCreate(ITreeItem parent) {
    var newName = await GetNewName(true, string.Empty, parent, _treeRepository.ValidateNewItemName, Icon!);
    if (string.IsNullOrEmpty(newName)) return;

    try {
      parent.IsExpanded = true;
      var item = _treeRepository.ItemCreate(parent, newName);
      if (ScrollToAfterCreate) TreeView.ScrollTo(item, false);
    }
    catch (Exception ex) {
      Log.Error(ex);
    }
  }

  public override async Task ItemRename(ITreeItem item) {
    var newName = await GetNewName(true, item.Name, item, _treeRepository.ValidateNewItemName, Icon!);
    if (string.IsNullOrEmpty(newName)) return;

    try {
      _treeRepository.ItemRename(item, newName);
    }
    catch (Exception ex) {
      Log.Error(ex);
    }
  }

  public override async Task ItemDelete(ITreeItem item) {
    if (!await _deleteAccepted(item.Name)) return;

    try {
      if (UseTreeDelete)
        _treeRepository.TreeItemDelete(item);
      else
        _treeRepository.ItemDelete(item);

      // collapse parent if doesn't have any sub items
      if (item.Parent is { Items.Count: 0 } parent)
        parent.IsExpanded = false;
    }
    catch (Exception ex) {
      Log.Error(ex);
    }
  }

  public override async Task ItemMoveToGroup(ITreeItem item) {
    var groups = Items.OfType<ITreeGroup>().Except([item.Parent!]).Cast<IListItem>().ToArray();
    var dlg = new SelectFromListDialog(groups, Res.IconGroup);
    if (await Dialog.ShowAsync(dlg) != 1 || dlg.SelectedItem is not ITreeItem group) return;
    await OnDrop(item, group, false, false);
  }

  public override Task OnDrop(object src, ITreeItem dest, bool aboveDest, bool copy) {
    // groups
    if (src is ITreeGroup srcGroup && dest is ITreeGroup destGroup) {
      GroupMove(srcGroup, destGroup, aboveDest);
      return Task.CompletedTask;
    }

    // items
    if (src is ITreeItem srcItem)
      if (copy)
        _treeRepository.ItemCopy(srcItem, dest);
      else
        _treeRepository.ItemMove(srcItem, dest, aboveDest);

    AfterDropEvent?.Invoke(this, new(src, dest, aboveDest, copy));
    return Task.CompletedTask;
  }

  public override async Task GroupMoveInItems(ITreeGroup group) {
    var itemsToMove = GroupGetItemsToMove(group).ToArray();
    if (itemsToMove.Length == 0) return;

    if (await Dialog.ShowAsync(new MessageDialog(
      _loc.Format(_loc.GroupMoveInItemsTitle, group.Name),
      _loc.FormatPlural(_loc.GroupMoveInItemsMessage, itemsToMove.Length),
      Res.IconQuestion,
      true)) != 1) return;

    foreach (var item in itemsToMove)
      _treeRepository.ItemMove(item, group, false);
  }

  protected static async Task<bool> _deleteAccepted(string name) =>
    await Dialog.ShowAsync(new MessageDialog(
      _loc.Get(_loc.DeleteTitle),
      _loc.Format(_loc.DeleteMessage, name),
      Res.IconQuestion,
      true)) == 1;
}

public class TreeCategory<TI, TG>(TreeView treeView, string icon, string name, int id, ITreeRepository<TI> tr, ITreeRepository<TG> gtr)
  : TreeCategory<TI>(treeView, icon, name, id, tr) where TI : class, ITreeItem where TG : class, ITreeItem {

  protected ITreeRepository<TG> _groupTreeRepository = gtr;

  public override async Task GroupCreate(ITreeItem parent) {
    var newName = await GetNewName(false, string.Empty, parent, _groupTreeRepository.ValidateNewItemName, Icon!);
    if (string.IsNullOrEmpty(newName)) return;

    _groupTreeRepository.ItemCreate(parent, newName);
  }

  public override async Task GroupRename(ITreeGroup group) {
    var newName = await GetNewName(false, group.Name, group, _groupTreeRepository.ValidateNewItemName, Icon!);
    if (string.IsNullOrEmpty(newName)) return;

    _groupTreeRepository.ItemRename(group, newName);
  }

  public override void GroupMove(ITreeGroup group, ITreeGroup dest, bool aboveDest) =>
    _groupTreeRepository.ItemMove(group, dest, aboveDest);

  public override async Task GroupDelete(ITreeGroup group) {
    if (!await _deleteAccepted(group.Name)) return;

    _groupTreeRepository.ItemDelete(group);
  }
}