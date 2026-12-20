# Retail Digital Twin Platform

### Spatial decision support for retail operations and visual merchandising

<p align="center">
  <img src="https://github.com/DiazIturbe/DiazIturbe/blob/main/retail-digital-twin-hero.png?raw=true" alt="Retail environment transitioning into a digital twin" width="760">
</p>

![Unity](https://img.shields.io/badge/Unity-6-222222?logo=unity&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?logo=csharp&logoColor=white)
![Python](https://img.shields.io/badge/Python-3.x-3776AB?logo=python&logoColor=white)
![WebGL](https://img.shields.io/badge/WebGL-Interactive-0078D4)
![Status](https://img.shields.io/badge/Status-Working_Prototype-20885E)

**[Explore the interactive store](https://diaziturbe.github.io/retail-digital-twin-platform/)** · [Watch the video walkthrough](https://www.youtube.com/watch?v=wC4Yr8rvEIE) · [Source code](source/) · [Portfolio](https://impactomex.wixsite.com/eportfolio)

Retail performance reports explain **what** is happening. A retail digital twin adds another dimension: **where** it is happening.

This platform connects product information, merchandising zones and physical store layouts in a navigable 3D environment, giving retail teams a spatial reference for planning, communicating and executing merchandising decisions.

## Project snapshot

- **Environment:** Interactive digital replica of a real retail store at a specific point in time
- **Scale:** 1,647 product-location records
- **Capabilities:** SKU search, operational filters, zone highlighting and automated navigation
- **Data pipeline:** Python-generated metadata, CSV integration and Unity visualization
- **Deployment:** Browser-accessible Unity WebGL prototype

The current version represents a captured store layout, not a live inventory or sensor-synchronized system.

## The challenge

Retail teams regularly rely on reports, floor plans, product catalogues and visual merchandising directives. These resources identify which products need attention, but often require considerable interpretation to understand where each product belongs, how displays relate to one another and what the intended customer-facing layout should look like.

Communicating a merchandising change across departments can therefore be difficult, especially when multiple fixtures, product priorities and spatial constraints are involved.

## The solution

The Retail Digital Twin Platform brings operational information into the physical context of the store. A searchable product catalogue is connected to a three-dimensional representation of its fixtures, departments and display zones.

Instead of interpreting a spreadsheet and a floor plan separately, teams can explore both within one interactive environment.

## From data to decisions

A practical merchandising planning scenario illustrates the value:

1. **Identify priorities.** Use product search and filters to locate best sellers, exclusive products, promotional items or products relevant to a planned release.
2. **Explore the floor.** Inspect existing fixtures, product adjacencies, merchandising zones and available context from different perspectives.
3. **Review placement options.** Consider how proposed merchandising changes would fit with neighboring products, visibility and customer-facing presentation.
4. **Communicate the plan.** Walk through the relevant zones and product locations to explain the intended sequence and placement to the team.
5. **Support execution.** Use the digital environment as a reference for store familiarization, merchandising directives and layout discussions.

This is a decision-support workflow, not an automated layout optimizer. The current WebGL experience supports exploration and communication of a captured layout; revised layouts require updates to the underlying model and metadata.

## Explore the platform

<p align="center">
  <a href="https://www.youtube.com/watch?v=wC4Yr8rvEIE">
    <img src="assets/readme/hero_store_view.png" alt="Interactive retail store overview — click to watch the video walkthrough" width="650">
  </a>
</p>

<p align="center">
  <a href="https://diaziturbe.github.io/retail-digital-twin-platform/">Open the interactive WebGL experience</a> · <a href="https://www.youtube.com/watch?v=wC4Yr8rvEIE">Watch the walkthrough</a>
</p>

### Product search and operational filters

Find a specific SKU or isolate groups of products by brand, department, gender, sport and merchandising attributes, including best sellers, sale and access products.

<p align="center">
  <img src="assets/readme/search_filters.png" alt="Product search and operational filters in the retail digital twin" width="650">
</p>

### Smart navigation

Unity's NavMesh system guides users to selected product locations. Teams can also explore the store freely, following routes and demonstrating how departments and display areas connect.

<p align="center">
  <img src="assets/readme/navigation_demo.png" alt="Navigation path through the store to a selected product" width="650">
</p>

### Product information in spatial context

Product images and metadata connect individual merchandise records with their physical display locations. This allows users to inspect products without losing their surroundings.

<p align="center">
  <img src="assets/readme/product_metadata.png" alt="Product metadata displayed within the 3D store environment" width="650">
</p>

### Merchandising zone visualization

Highlight display walls and zones to communicate the location and distribution of merchandise, supporting discussions about layout, branding and department organization.

<p align="center">
  <img src="assets/readme/zone_highlighting.png" alt="Merchandising zones highlighted across the store" width="650">
</p>

## System architecture

The platform combines a Python-based data preparation pipeline with a Unity environment. Product and location metadata are structured into CSV files and imported into the 3D model, where they support product discovery, filtering, visualization and navigation.

<p align="center">
  <img src="assets/readme/system_architecture.png" alt="Digital twin system architecture from operational data through Python and Unity to the interactive WebGL experience" width="800">
</p>

The separation of metadata from visualization provides a foundation for updating operational information without rebuilding every part of the store environment manually.

## Engineering behind the platform

The project combines a modeled store layout, product-location mapping, data preparation and interactive development. The Unity authoring environment supports the construction and configuration of display zones and fixtures.

<p align="center">
  <img src="assets/readme/display_zone_editor.png" alt="Unity display zone editor used to configure merchandising zones" width="650">
</p>

| Layer | Technologies |
| --- | --- |
| Interactive 3D environment | Unity 6, C# |
| Data preparation | Python, CSV |
| Product discovery and visualization | Unity UI, metadata-driven filters |
| Spatial navigation | Unity NavMesh |
| Deployment | Unity WebGL, GitHub Pages |

## Future opportunities

The current platform demonstrates the value of connecting product information with physical space. Adding further operational datasets could expand its analytical capabilities:

| Opportunity | Potential decision-support application |
| --- | --- |
| Traffic and movement | Understand customer flow and relative exposure of merchandise zones |
| Sales and merchandise value | Compare the distribution of product value, sales and sell-through across fixtures |
| Color flow and visual balance | Evaluate merchandising composition across the floor |
| Product affinity | Explore products frequently purchased together, such as footwear and socks, to inform adjacency decisions |
| Layout scenarios | Compare alternative merchandising arrangements before physical implementation |
| Live data and spatial integration | Explore inventory synchronization, Azure Digital Twins, GIS and multi-store environments |

These are future opportunities, not functionality currently implemented in the public WebGL build.

## Repository structure

This repository contains the deployed WebGL application, visual documentation and eight selected original C# components. The source collection is separate from the compiled build and is not a complete editable Unity project.

```text
📁 Build/                  Compiled Unity WebGL application
📁 StreamingAssets/        Runtime data and resources
📁 TemplateData/           WebGL presentation assets
📁 assets/
   └── 📁 readme/          Documentation screenshots and diagrams
📁 source/                 Selected Unity C# source and technical documentation
   └── 📁 unity/           Data, navigation, visualization, UI and legacy components
📄 index.html              WebGL application entry point
📄 README.md               Project documentation
```

**[Explore the Unity source components](source/README.md)** — eight original C# scripts, organized by responsibility, with a technical overview of their dependencies and relationships.

## Author

**Diego Díaz Iturbe**

Business Transformation · Data & Analytics · Digital Innovation

[Portfolio](https://impactomex.wixsite.com/eportfolio) · [LinkedIn](https://www.linkedin.com/in/diaziturbe/)
