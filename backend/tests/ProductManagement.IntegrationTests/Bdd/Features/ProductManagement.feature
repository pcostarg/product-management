Feature: Product Inventory Management
  As an API consumer
  I want to create, search, filter, and adjust stock for products
  So that inventory levels stay accurate and every product has a unique 6-digit ID

  Scenario: Creating a product assigns a unique 6-digit ID and stores initial stock
    When I create a product named "Laser Interferometer" with price 2499.99 and stock 10
    Then the response status code should be 201
    And the created product should have a 6-digit identifier
    And the product stock quantity should be 10

  Scenario: Adding and decrementing stock updates available inventory
    Given an existing product named "Collimator Lens" with price 180.00 and stock 15
    When I add 5 units to the product stock
    Then the response status code should be 200
    And the product stock quantity should be 20
    When I decrement 8 units from the product stock
    Then the response status code should be 200
    And the product stock quantity should be 12

  Scenario: Decrementing more stock than available returns a conflict error
    Given an existing product named "Precision Prism" with price 95.00 and stock 4
    When I decrement 10 units from the product stock
    Then the response status code should be 409
    And querying the product should still report stock quantity 4

  Scenario: Searching by partial name and filtering by stock range returns matching products
    Given an existing product named "BDD-Filterable Sensor" with price 120.00 and stock 6
    When I search for products matching "BDD-Filterable"
    Then the response status code should be 200
    And the search results should include the created product with stock 6
    When I query products with stock between 5 and 7
    Then the response status code should be 200
    And the search results should include the created product with stock 6
