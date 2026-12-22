using Atria.Business.Models;
using Atria.Business.Services.Messaging.Models;
using Atria.Common.Models.Generic;
using Atria.Common.NetworkFamilies.Models;
using Atria.Common.NetworkFamilies.Registry;
using Atria.Core.Business.Models.Dto.Feed;
using Atria.Core.Data.Entities.Feeds;
using MapsterMapper;

namespace Atria.Core.Business.Mapper.Helpers;

public sealed class FeedMappingHelper(IMapper mapper, INetworkDatasetRegistry datasets)
{
    public FeedDto ToDto(Feed source)
    {
        var dto = mapper.Map<FeedDto>(source);

        dto.DataType = datasets.KeyOf(source.DataType);

        return dto;
    }

    public PagedList<FeedDto> ToPage(PagedList<Feed> sources)
        => new()
        {
            TotalCount = sources.TotalCount,
            Items = sources.Items.Select(ToDto).ToList(),
        };

    public Feed ToEntity(CreateFeedDto source, NetworkDataset dataset)
    {
        var entity = mapper.Map<Feed>(source);

        entity.DataType = dataset.Id;

        return entity;
    }

    public void ApplyDto(Feed target, UpdateFeedDto source, NetworkDataset dataset)
    {
        mapper.Map(source, target);

        target.DataType = dataset.Id;
    }

    public TestRequest ToTestRequest(TestRequestDto source)
        => mapper.Map<TestRequest>(source);

    public TestResultDto ToTestResultDto(TestResult source)
        => mapper.Map<TestResultDto>(source);

    public List<ResultDto> ToResults(IEnumerable<FeedMessageModel> sources)
        => mapper.Map<List<ResultDto>>(sources);

    public ResultDto ToResult(FeedMessageModel source)
        => mapper.Map<ResultDto>(source);
}
