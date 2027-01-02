using Dollcov.Core;

namespace Dollcov.Data
{
    /// <summary>
    /// 기본 자료 전체를 등록한다. 상인 판매 목록이 물건 값을 읽으므로 물건이 먼저다.
    /// 모드 자료는 이 다음에 덮어쓴다 (Systems/Modding).
    /// </summary>
    public static class BaseContent
    {
        public static void Register()
        {
            ContentRegistry.ClearAll();
            BaseItems.Register();
            BaseContainers.Register();
            BaseMaps.Register();
            BaseNotes.Register();
            BaseEnemies.Register();
            BaseWardrobe.Register();
            BaseQuests.Register();
            BaseHideout.Register();
            BaseCompanions.Register();
            BaseDwelling.Register();
            BaseTraders.Register();
            BaseLooks.Register();
            BaseBody.Register();
            BaseOutfits.Register();
            BaseAvatars.Register();
        }
    }
}
