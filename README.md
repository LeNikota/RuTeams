## To run
```bash
cd $(git rev-parse --show-toplevel)
JWT_SECRET=$(openssl rand -base64 48) docker compose up --build
```

## View working dockers
```
docker ps
```