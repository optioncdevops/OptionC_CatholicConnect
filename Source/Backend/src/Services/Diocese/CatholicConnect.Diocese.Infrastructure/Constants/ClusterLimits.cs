namespace CatholicConnect.Diocese.Infrastructure.Constants
{
    /// <summary>
    /// Field limits of the cluster form (dbo.Cluster, script 848). The validator and the frontend mirror them; Diocese.usp_Cluster_Manage stays authoritative for the rules
    /// that need data (live parishes of the diocese, one cluster per parish).
    /// </summary>
    public static class ClusterLimits
    {
        /// <summary>The most characters of the Id (dbo.Cluster.Code).</summary>
        public const int CodeMaxLength = 20;

        /// <summary>The most characters of the name (dbo.Cluster.Name).</summary>
        public const int NameMaxLength = 250;

        /// <summary>The fewest parishes a cluster holds (the main parish included).</summary>
        public const int MinParishes = 2;

        /// <summary>The most parishes one cluster may hold (a bounded list, so the form and the card show it whole).</summary>
        public const int MaxParishes = 50;
    }
}
