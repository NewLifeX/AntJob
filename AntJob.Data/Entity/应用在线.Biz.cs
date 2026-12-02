using System;
using System.Collections.Generic;
using NewLife;
using NewLife.Data;
using XCode;
using XCode.Membership;

namespace AntJob.Data.Entity;

/// <summary>应用在线。各应用多实例在线</summary>
public partial class AppOnline : EntityBase<AppOnline>
{
    #region 对象操作
    static AppOnline()
    {
        // 累加字段
        //var df = Meta.Factory.AdditionalFields;
        //df.Add(__.AppID);

        // 过滤器 UserInterceptor、TimeInterceptor、IPInterceptor
        Meta.Interceptors.Add<TimeInterceptor>();
        Meta.Interceptors.Add<IPInterceptor>();
        Meta.Interceptors.Add<TraceInterceptor>();
    }
    #endregion

    #region 扩展属性
    ///// <summary>应用</summary>
    //[XmlIgnore]
    ////[ScriptIgnore]
    //public App App => Extends.Get(nameof(App), k => App.FindByID(AppID));

    ///// <summary>应用</summary>
    //[XmlIgnore]
    ////[ScriptIgnore]
    //[DisplayName("应用")]
    //[Map(__.AppID)]
    //public String AppName => App?.Name;
    #endregion

    #region 扩展查询
    /// <summary>根据编号查找</summary>
    /// <param name="id">编号</param>
    /// <returns>实体对象</returns>
    public static AppOnline FindByID(Int32 id)
    {
        if (id <= 0) return null;

        return Find(_.ID == id);
    }

    /// <summary>根据实例查找</summary>
    /// <param name="instance">实例</param>
    /// <returns>实体对象</returns>
    public static AppOnline FindByInstance(String instance) => FindByInstance(instance, true);

    /// <summary>根据实例查找</summary>
    /// <param name="instance">实例</param>
    /// <param name="useCache">是否使用实体缓存，冲突后回源数据库时应传入 false</param>
    /// <returns>实体对象</returns>
    public static AppOnline FindByInstance(String instance, Boolean useCache)
    {
        // 实体缓存
        if (useCache && Meta.Session.Count < 1000) return Meta.Cache.Find(e => e.Instance == instance);

        return Find(_.Instance == instance);
    }

    /// <summary>根据实例查询数量</summary>
    /// <param name="instance">实例</param>
    /// <returns>记录数</returns>
    public static Int32 FindCountByInstance(String instance) => (Int32)FindCount(_.Instance == instance);

    /// <summary>根据应用查找</summary>
    /// <param name="appid">应用</param>
    /// <returns>实体列表</returns>
    public static IList<AppOnline> FindAllByAppID(Int32 appid)
    {
        // 实体缓存
        if (Meta.Session.Count < 1000) return Meta.Cache.FindAll(e => e.AppID == appid);

        return FindAll(_.AppID == appid);
    }

    /// <summary>根据客户端查找</summary>
    /// <param name="client">客户端</param>
    /// <returns>实体列表</returns>
    public static IList<AppOnline> FindAllByClient(String client)
    {
        if (client.IsNullOrEmpty()) return new List<AppOnline>();

        // 实体缓存
        if (Meta.Session.Count < 1000) return Meta.Cache.FindAll(e => e.Client.EqualIgnoreCase(client));

        return FindAll(_.Client == client);
    }
    #endregion

    #region 高级查询
    /// <summary>高级查询</summary>
    /// <param name="appid"></param>
    /// <param name="start"></param>
    /// <param name="end"></param>
    /// <param name="key"></param>
    /// <param name="p"></param>
    /// <returns></returns>
    public static IEnumerable<AppOnline> Search(Int32 appid, DateTime start, DateTime end, String key, PageParameter p)
    {
        var exp = new WhereExpression();

        if (appid > 0) exp &= _.AppID == appid.ToInt();
        if (!key.IsNullOrEmpty()) exp &= SearchWhereByKeys(key);
        exp &= _.CreateTime.Between(start, end);

        return FindAll(exp, p);
    }

    /// <summary>获取UpdateTime距now，减指定参数分钟的数据</summary>
    /// <param name="norunMin"></param>
    /// <returns></returns>
    public static IList<AppOnline> GetOnlines(Int32 norunMin = 10)
    {
        var now = DateTime.Now;
        var exp = new WhereExpression();
        exp &= _.UpdateTime <= now.AddMinutes(-norunMin);

        return FindAll(exp);
    }

    /// <summary>根据应用查询</summary>
    /// <param name="appid"></param>
    /// <param name="p"></param>
    /// <returns></returns>
    public static IList<AppOnline> SearchByAppID(Int32 appid, PageParameter p)
    {
        // 实体缓存
        if (Meta.Session.Count < 1000) return Meta.Cache.FindAll(e => e.AppID == appid);

        return FindAll(_.AppID == appid, p);
    }
    #endregion

    #region 业务操作
    /// <summary>删除指定更新时间之前的在线记录</summary>
    /// <param name="time">截止时间，更新时间小于等于该时间的记录将被删除</param>
    /// <returns>删除条数</returns>
    public static Int32 DeleteByUpdateTimeBefore(DateTime time) => Delete(_.UpdateTime <= time);

    /// <summary>转模型类</summary>
    /// <returns></returns>
    public PeerModel ToModel()
    {
        return new PeerModel
        {
            Instance = Instance,
            Client = Client,
            Machine = Name,
            Version = Version,

            CreateTime = CreateTime,
            UpdateTime = UpdateTime,
        };
    }

    /// <summary>根据编码查询或添加</summary>
    /// <remarks>实体缓存可能尚未包含其它节点刚写入的记录，未命中时回源数据库确认，避免重复创建在线实例</remarks>
    /// <param name="sessionid"></param>
    /// <returns></returns>
    public static AppOnline GetOrAdd(String sessionid)
    {
        var online = FindByInstance(sessionid);
        online ??= Find(_.Instance == sessionid);

        return online ?? new AppOnline { Instance = sessionid, Enable = true };
    }
    #endregion
}