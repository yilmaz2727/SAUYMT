using SAUYMT.Domain.Common;
using SAUYMT.Domain.Sponsorship;

namespace SAUYMT.UnitTests;

public sealed class SponsorshipRulesTests
{
    [Theory][InlineData(OpportunityStatus.Research,OpportunityStatus.ToContact)][InlineData(OpportunityStatus.Contacted,OpportunityStatus.Negotiating)][InlineData(OpportunityStatus.OfferSent,OpportunityStatus.AwaitingReply)]
    public void Sequential_transitions_are_valid(OpportunityStatus from,OpportunityStatus to)=>SponsorshipRules.ValidateTransition(from,to,"");
    [Theory][InlineData(OpportunityStatus.Research,OpportunityStatus.Won)][InlineData(OpportunityStatus.Research,OpportunityStatus.Negotiating)][InlineData(OpportunityStatus.Won,OpportunityStatus.Research)][InlineData(OpportunityStatus.Lost,OpportunityStatus.Research)]
    public void Invalid_transitions_are_rejected(OpportunityStatus from,OpportunityStatus to)=>Assert.Throws<BusinessRuleException>(()=>SponsorshipRules.ValidateTransition(from,to,""));
    [Fact]public void Lost_requires_a_reason()=>Assert.Throws<BusinessRuleException>(()=>SponsorshipRules.ValidateTransition(OpportunityStatus.Negotiating,OpportunityStatus.Lost," "));
    [Fact]public void Agreement_without_delivery_is_awaiting_delivery()=>Assert.Equal(AgreementStatus.AwaitingDelivery,SponsorshipRules.DeliveryStatus([(100,0),(5000,0)]));
    [Fact]public void Partial_delivery_does_not_mean_complete()=>Assert.Equal(AgreementStatus.Partial,SponsorshipRules.DeliveryStatus([(100,100),(5000,2500)]));
    [Fact]public void All_lines_must_be_delivered()=>Assert.Equal(AgreementStatus.Delivered,SponsorshipRules.DeliveryStatus([(100,100),(5000,5000)]));
    [Theory][InlineData(0)][InlineData(-1)][InlineData(0.001)]public void Invalid_values_rejected(double value)=>Assert.Throws<BusinessRuleException>(()=>SponsorshipRules.Positive((decimal)value));
}
