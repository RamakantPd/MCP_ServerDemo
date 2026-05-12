namespace MCP_ServerDemo.RAG;

using MCP_ServerDemo.RAG.Services;
using Microsoft.SemanticKernel;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddRAGServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Add core RAG services
        services.AddSingleton<IEmbeddingService, EmbeddingService>();
        services.AddSingleton<IVectorStore, InMemoryVectorStore>();
        services.AddScoped<IDocumentLoader, DocumentLoader>();
        services.AddScoped<IRAGService, RAGService>();

        // Configure Semantic Kernel
        var kernelBuilder = Kernel.CreateBuilder();
        
        var azureOpenAiEndpoint = configuration["AzureOpenAI:Endpoint"];
        var azureOpenAiKey = configuration["AzureOpenAI:ApiKey"];
        var embeddingDeployment = configuration["AzureOpenAI:EmbeddingDeployment"] ?? "text-embedding-ada-002";
        var chatDeployment = configuration["AzureOpenAI:ChatDeployment"] ?? "gpt-4";

        if (!string.IsNullOrEmpty(azureOpenAiEndpoint) && !string.IsNullOrEmpty(azureOpenAiKey))
        {
            // Use Azure OpenAI for both embeddings and chat
            kernelBuilder.AddAzureOpenAITextEmbeddingGeneration(embeddingDeployment, azureOpenAiEndpoint, azureOpenAiKey);
            kernelBuilder.AddAzureOpenAIChatCompletion(chatDeployment, azureOpenAiEndpoint, azureOpenAiKey);
        }

        var kernel = kernelBuilder.Build();
        services.AddSingleton(kernel);

        return services;
    }
}
