# OmniFlow.Ui

Shared UI component library for all OmniFlow Blazor applications.

## Installation

Add a project reference:
```xml
<ProjectReference Include="..\OmniFlow.Ui\OmniFlow.Ui.csproj" />
```

## Usage

### 1. Add the namespace to your `_Imports.razor`:
```razor
@using OmniFlow.Ui.Components
```

### 2. Include the CSS in your `App.razor` or layout:
```html
<link rel="stylesheet" href="_content/OmniFlow.Ui/css/omniflow-ui.css" />
```

Or copy/link the CSS locally for customization.

### 3. Include required external dependencies:
```html
<!-- Google Material Icons -->
<link href="https://fonts.googleapis.com/icon?family=Material+Icons" rel="stylesheet">

<!-- Tailwind CSS -->
<script src="https://cdn.tailwindcss.com"></script>
```

## Components

| Component | Description |
|-----------|-------------|
| `OAlert` | Alert/notification box with variants (Success, Danger, Warning, Info) |
| `OBadge` | Status badges with color variants |
| `OButton` | Button with variants (Primary, Secondary, Danger, Icon, Ghost) |
| `OCard` | Glassmorphism card with header/footer slots |
| `OCheckbox` | Styled checkbox with label |
| `ODataTable` | Data table with sorting, selection, and expandable rows |
| `OFormGroup` | Form field wrapper with label and validation |
| `OInput` | Text input with icons and validation states |
| `OModal` | Dialog/modal component with size options |
| `OPageHeader` | Page header with icon, title, subtitle, actions |
| `OProgressBar` | Progress indicator with variants |
| `OSelect` | Dropdown select component |
| `OSpinner` | Loading spinner |
| `OToast` | Toast notification |
| `OUploadArea` | Drag & drop file upload area |

## Theming

The accent color is configurable via CSS custom properties in `:root`:

```css
:root {
    /* Primary accent color: #128ABF (OmniFlow Blue) */
    --accent-h: 199;      /* Hue (0-360) */
    --accent-s: 82%;      /* Saturation */
    --accent-l: 41%;      /* Lightness */
    --accent-rgb: 18, 138, 191;  /* RGB for rgba() */
}
```

### Example: Change to purple
```css
:root {
    --accent-h: 263;
    --accent-s: 90%;
    --accent-l: 51%;
    --accent-rgb: 139, 92, 246;
}
```

## Component Examples

### OButton
```razor
<OButton Text="Save" Icon="save" OnClick="HandleSave" />
<OButton Text="Delete" Variant="OButton.ButtonVariant.Danger" />
<OButton Variant="OButton.ButtonVariant.Icon" Icon="close" />
```

### OCard
```razor
<OCard Title="Settings" Icon="settings" IconVariant="OCard.CardIconVariant.Blue">
    <p>Card content here</p>
</OCard>
```

### OModal
```razor
<OModal @bind-IsVisible="_showModal" Title="Confirm" Size="OModal.ModalSize.Small">
    <ChildContent>
        <p>Are you sure?</p>
    </ChildContent>
    <FooterContent>
        <OButton Text="Cancel" Variant="OButton.ButtonVariant.Secondary" OnClick="Close" />
        <OButton Text="Confirm" OnClick="Confirm" />
    </FooterContent>
</OModal>
```

### OInput
```razor
<OInput Label="Email" 
        Type="email" 
        Placeholder="Enter email"
        IconLeft="email"
        @bind-Value="_email" />
```

### OAlert
```razor
<OAlert Variant="OAlert.AlertVariant.Success" 
        Icon="check_circle" 
        Message="Operation completed!" />
```

## Design System

The library implements a glassmorphism design with:
- Semi-transparent backgrounds with backdrop blur
- Subtle borders and shadows
- Smooth hover transitions
- Dark theme optimized
- Compact, information-dense layouts

## License

Internal OmniFlow component library.
