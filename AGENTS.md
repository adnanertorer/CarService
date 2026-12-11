# CarService application conventions

- Use `src/Adoroid.CarService.Application/Features/Bookings` as the reference for new application features. Use the correctly spelled `Queries` directory for new work.
- Give each operation a descriptive folder. Put handlers that create, update, or delete data under `Features/<Feature>/Commands/<Operation>` and read-only handlers under `Features/<Feature>/Queries/<Operation>`. Keep the Poseidon request and handler near each other. Put FluentValidation validators under the operation's `Validators` subfolder.
- Put DTOs under the feature's `Dtos` folder, repository contracts under `Abstracts`, and domain-to-DTO mapping extensions under `MapperExtensions` when needed.
- Define application enum types in the Domain layer under `src/Adoroid.CarService.Domain/Enums`. Reference those types from other layers.
- Keep business and validation messages in the feature's `ExceptionMessages` folder. Reuse common templates from `Common/ValidationMessages` where they fit. Return those messages from handlers and validators instead of inline literals.
- Follow `src/Adoroid.CarService.Persistence/Repositories/BookingRepository.cs` for tenant-aware repositories. Implement the feature's repository contract with `TenantRepositoryBase`, pass the current user and tenant providers plus the DbContext audit setting, and use its tenant-filtered query and write methods. Expose feature repositories through `IUnitOfWork`.
- Route application commands and queries through the Poseidon mediator. Keep endpoints focused on HTTP binding, authorization, and response mapping. Keep EF queries and transactional persistence in Persistence.
