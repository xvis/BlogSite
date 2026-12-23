import { TestBed } from '@angular/core/testing';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { BlogService } from './blog.service';
import { Blog } from './blog.model';

describe('BlogService', () => {
  let service: BlogService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(BlogService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('searches by category and inclusive date range through the gateway API', () => {
    const result: Blog[] = [{
      id: 8,
      title: 'Thoughtful writing about software systems',
      category: 'Development and Architecture',
      article: 'A complete article.',
      authorName: 'Asha',
      createdAt: '2026-06-10T12:00:00Z',
    }];

    service.search('Development and Architecture', '2026-06-01', '2026-06-30').subscribe((blogs) => {
      expect(blogs).toEqual(result);
    });

    const request = http.expectOne((req) => req.url === '/api/v1.0/blogsite/blogs');
    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('category')).toBe('Development and Architecture');
    expect(request.request.params.get('from')).toBe('2026-06-01T00:00:00.000Z');
    expect(request.request.params.get('to')).toBe('2026-06-30T23:59:59.999Z');
    request.flush(result);
  });

  it('sends authenticated requests for the current user blogs', () => {
    service.getMyBlogs().subscribe();

    const request = http.expectOne('/api/v1.0/blogsite/user/getall');
    request.flush([]);
  });

  it('updates a blog using the authenticated PUT endpoint', () => {
    const blog: Blog = {
      id: 8,
      title: 'Thoughtful writing about software systems',
      category: 'Development and Architecture',
      article: 'A complete article.',
      authorName: 'Asha',
      createdAt: '2026-06-10T12:00:00Z',
    };

    service.updateBlog(blog).subscribe((updated) => expect(updated).toEqual(blog));

    const request = http.expectOne('/api/v1.0/blogsite/user/blogs/update/8');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ title: blog.title, category: blog.category, article: blog.article });
    request.flush(blog);
  });

  it('creates a blog through the user API', () => {
    service.createBlog('A thoughtful blog title', 'Development and Architecture', 'A long article body').subscribe();

    const request = http.expectOne('/api/v1.0/blogsite/user/blogs/add/A%20thoughtful%20blog%20title');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ category: 'Development and Architecture', article: 'A long article body' });
    request.flush({});
  });

  it('deletes a blog by its encoded title', () => {
    service.deleteMyBlog('A thoughtful blog title').subscribe();

    const request = http.expectOne('/api/v1.0/blogsite/user/delete/A%20thoughtful%20blog%20title');
    expect(request.request.method).toBe('DELETE');
    request.flush(null);
  });
});
