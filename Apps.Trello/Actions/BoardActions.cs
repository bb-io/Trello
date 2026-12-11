using Apps.Trello.Actions.Base;
using Apps.Trello.Models.Entities;
using Apps.Trello.Models.Requests.Board;
using Apps.Trello.Models.Responses.Board;
using Apps.Trello.Utils;
using Blackbird.Applications.Sdk.Common;
using Blackbird.Applications.Sdk.Common.Actions;
using Blackbird.Applications.Sdk.Common.Exceptions;
using Blackbird.Applications.Sdk.Common.Invocation;
using Manatee.Trello;

namespace Apps.Trello.Actions;

[ActionList("Boards")]
public class BoardActions(InvocationContext invocationContext) : TrelloActions(invocationContext)
{    
    [Action("List boards", Description = "List all user boards")]
    public async Task<ListBoardsResponse> ListBoards()
    {
        var me = await Client.Me();
        await me.Boards.Refresh();

        var boards = me.Boards.Select(x => new BoardEntity(x)).ToArray();
        return new(boards);
    }        
    
    [Action("List starred boards", Description = "List all boards starred by the user")]
    public async Task<ListBoardsResponse> ListStarredBoards()
    {
        var me = await Client.Me();
        await me.StarredBoards.Refresh();

        var refreshTasks = me.StarredBoards.Select(x => x.Board.Refresh());
        await Task.WhenAll(refreshTasks);

        var boards = me.StarredBoards.Select(x => new BoardEntity(x.Board)).ToArray();
        return new(boards);
    }    
    
    [Action("Create board", Description = "Create a new board")]
    public async Task<CreateBoardResponse> CreateBoard([ActionParameter] CreateBoardRequest input)
    {
        var me = await Client.Me();
        if (string.IsNullOrWhiteSpace(input.Name))
        {
            throw new PluginMisconfigurationException("Board name cannot be empty. Please check the input and try again");
        }

        var board = await TrelloErrorHandler.ExecuteAsync(() => me.Boards.Add(input.Name, input.Description));
        
        return new(board);
    }    
    
    [Action("Get board", Description = "Get board details")]
    public async Task<BoardEntity> GetBoard([ActionParameter] BoardRequest input)
    {
        var board = await GetBoardData(input.BoardId);
        return new(board);
    }     
    
    [Action("Update board", Description = "Update board details")]
    public Task UpdateBoard(
        [ActionParameter] BoardRequest board,
        [ActionParameter] UpdateBoardRequest input)
    {
        var updateBoard = new Board(board.BoardId)
        {
            Name = input.Name,
            Description = input.Description,
            IsClosed = input.IsClosed,
            IsSubscribed = input.IsSubscribed,
        };

        return updateBoard.Refresh();
    }    
    
    [Action("Delete board", Description = "Delete specific board")]
    public Task DeleteBoard([ActionParameter] BoardRequest input)
        => new Board(input.BoardId).Delete();
}