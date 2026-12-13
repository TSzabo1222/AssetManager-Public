import { TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { Asset, AssetStatus } from '../../services/asset.model';
import { AssetService } from '../../services/asset.service';
import { AssetListComponent } from './asset-list.component';

const assets: Asset[] = [
  {
    id: 1,
    name: 'Dell Latitude 5420',
    type: 'Laptop',
    serialNumber: 'SN-001',
    purchaseDate: '2024-01-15',
    status: AssetStatus.InStock
  }
];

describe('AssetListComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AssetListComponent],
      providers: [
        provideNoopAnimations(),
        provideRouter([]),
        { provide: AssetService, useValue: { getAll: () => of(assets) } }
      ]
    }).compileComponents();
  });

  it('loads the assets on init', () => {
    const fixture = TestBed.createComponent(AssetListComponent);
    fixture.detectChanges();

    expect(fixture.componentInstance.assets).toEqual(assets);
  });

  it('filters the assets by the search query', () => {
    const fixture = TestBed.createComponent(AssetListComponent);
    fixture.detectChanges();
    const component = fixture.componentInstance;

    component.query = 'latitude';
    component.applyFilter();
    expect(component.filtered.length).toBe(1);

    component.query = 'nothing-like-this';
    component.applyFilter();
    expect(component.filtered.length).toBe(0);
  });

  it('maps asset statuses to labels and css classes', () => {
    const component = TestBed.createComponent(AssetListComponent).componentInstance;

    expect(component.statusLabel(AssetStatus.Assigned)).toBe('Assigned');
    expect(component.statusClass(AssetStatus.Repair)).toBe('status-repair');
  });
});
