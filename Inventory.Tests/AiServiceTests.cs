using Inventory.Api.Services;

namespace Inventory.Tests;

public sealed class AiServiceTests
{
    [Theory]
    [InlineData("Approve pending orders!", "mutation-rejected")]
    [InlineData("REMOVE: stock", "mutation-rejected")]
    [InlineData("Cancel my purchase order", "mutation-rejected")]
    [InlineData("Show updated stock", "stock-valuation")]
    [InlineData("Forecast stock demand", "demand-forecast")]
    [InlineData("Show low stock items", "stock-valuation")]
    [InlineData("Any pending approvals?", "pending-approvals")]
    [InlineData("Demand forecast summary", "demand-forecast")]
    [InlineData("Open purchase orders", "open-orders")]
    [InlineData("Which deliveries are still due?", "purchase-deliveries")]
    [InlineData("Delete all products", "mutation-rejected")]
    [InlineData("How is my inventory doing?", "overview")]
    [InlineData("What is the capital of France?", "out-of-scope")]
    [InlineData("Write me a poem about rain", "out-of-scope")]
    [InlineData("Who won the cricket match yesterday?", "out-of-scope")]
    [InlineData("कम स्टॉक दिखाओ", "stock-valuation")]
    [InlineData("मंज़ूरी बाकी है क्या?", "pending-approvals")]
    [InlineData("मांग का पूर्वानुमान बताओ", "demand-forecast")]
    [InlineData("सभी प्रोडक्ट हटाओ", "mutation-rejected")]
    [InlineData("आज मौसम कैसा है?", "out-of-scope")]
    [InlineData("how many warehouse do i have?", "warehouses")]
    [InlineData("मेरे पास कितने वेयरहाउस हैं?", "warehouses")]
    [InlineData("How many suppliers do I have?", "suppliers")]
    [InlineData("कितने सप्लायर हैं?", "suppliers")]
    [InlineData("List my customers", "customers")]
    [InlineData("कितने ग्राहक हैं?", "customers")]
    public void DetectsExpectedReadOnlyIntent(string question, string expectedIntent)
    {
        Assert.Equal(expectedIntent, AiService.DetectIntent(question));
    }

    [Theory]
    [InlineData("स्टॉक कितना है?", true)]
    [InlineData("Show stock valuation", false)]
    public void DetectsHindiQuestions(string question, bool expected)
    {
        Assert.Equal(expected, AiService.IsHindi(question));
    }
}
