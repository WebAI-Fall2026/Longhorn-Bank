using LonghornBank.Models;

namespace LonghornBank.Utilities
{
    // The business rule for "can this transaction be disputed right now?" lives in ONE place.
    // Both the Transaction Details page (to decide whether to show the Dispute button) and the
    // dispute form's controller (to enforce the rule) call this method, so they can never disagree.
    public static class DisputeRules
    {
        // Returns null if the customer MAY file a dispute.
        // Otherwise returns a message explaining why they may not.
        public static string? GetBlockReason(IEnumerable<Dispute> existingDisputes)
        {
            // Project rule: once a dispute is ACCEPTED, the transaction can never be disputed again.
            if (existingDisputes.Any(d => d.DisputeStatus == DisputeStatus.Accepted))
            {
                return "A dispute on this transaction was accepted, so it cannot be disputed again.";
            }

            // A dispute that is still waiting for an admin cannot be changed, and we do not allow a
            // second one at the same time. (This also stops a double-click from filing it twice.)
            if (existingDisputes.Any(d => d.DisputeStatus == DisputeStatus.Submitted))
            {
                return "A dispute for this transaction is already waiting for an admin to review it.";
            }

            // Rejected and Adjusted disputes do NOT block: the project says the customer may submit
            // a new dispute, and it is created as a brand-new dispute (not an update of the old one).
            return null;
        }
    }
}
