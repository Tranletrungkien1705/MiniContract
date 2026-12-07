using Microsoft.EntityFrameworkCore;
using MiniContract.Models;

namespace MiniContract.Data;

public partial class AppDbContext
{
    public DbSet<MasterChannelItem> MasterChannelItems => Set<MasterChannelItem>();

    private void OnModelCreatingMasterCatalog(ModelBuilder b)
    {
        b.Entity<MasterChannelItem>(e =>
        {
            e.HasIndex(x => new { x.OrgId, x.ChannelCode }).IsUnique();
            e.HasQueryFilter(x => x.OrgId == _orgId);
        });
    }
}
